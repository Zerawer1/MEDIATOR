using Dispatch.Infrastructure;
using Dispatch.Models;
using Dispatch.Services;

namespace Dispatch.Mediators;

public sealed class EmergencyCoordinator : IEmergencyMediator
{
    private readonly DispatchLogger _logger;
    private readonly object _syncRoot = new();
    private readonly Queue<Incident> _waitingIncidents = new();
    private readonly List<Task> _activeIncidents = [];

    private readonly ResourcePool _policeUnits = new("police unit", 4);
    private readonly ResourcePool _ambulances = new("ambulance", 3);
    private readonly ResourcePool _fireCrews = new("fire crew", 2);

    private PoliceDepartment? _police;
    private AmbulanceService? _ambulance;
    private FireDepartment? _fireDepartment;
    private TrafficControl? _trafficControl;
    private UtilityService? _utilityService;

    public EmergencyCoordinator(DispatchLogger logger)
    {
        _logger = logger;
    }

    public void RegisterService(EmergencyService service)
    {
        switch (service)
        {
            case PoliceDepartment police:
                _police = police;
                break;
            case AmbulanceService ambulance:
                _ambulance = ambulance;
                break;
            case FireDepartment fireDepartment:
                _fireDepartment = fireDepartment;
                break;
            case TrafficControl trafficControl:
                _trafficControl = trafficControl;
                break;
            case UtilityService utilityService:
                _utilityService = utilityService;
                break;
            default:
                throw new ArgumentException($"Unsupported service type: {service.GetType().Name}", nameof(service));
        }

        _logger.Write($"Coordinator: registered {service.Name}");
    }

    public Task NotifyAsync(object sender, string eventType, Incident incident, CancellationToken cancellationToken = default)
    {
        var senderName = sender is EmergencyService service ? service.Name : sender.GetType().Name;
        _logger.Write($"{senderName}: reported {eventType} at {incident.Location} ({incident.Priority}, id {incident.ShortId})");

        StartOrQueue(incident, cancellationToken);
        return Task.CompletedTask;
    }

    public async Task WaitForCompletionAsync()
    {
        while (true)
        {
            Task[] tasks;

            lock (_syncRoot)
            {
                tasks = _activeIncidents.Where(task => !task.IsCompleted).ToArray();

                if (tasks.Length == 0 && _waitingIncidents.Count == 0)
                {
                    return;
                }
            }

            if (tasks.Length > 0)
            {
                await Task.WhenAll(tasks);
            }
            else
            {
                await Task.Delay(100);
            }
        }
    }

    private void StartOrQueue(Incident incident, CancellationToken cancellationToken)
    {
        var request = BuildResourceRequest(incident);

        lock (_syncRoot)
        {
            if (!CanAllocate(request))
            {
                EnqueueByPriority(incident);
                _logger.Write($"Coordinator: resources unavailable, incident {incident.ShortId} queued");
                LogResources();
                return;
            }

            Allocate(request);
            StartIncidentProcessing(incident, request, cancellationToken);
            LogResources();
        }
    }

    // The coordinator owns all cross-service decisions, so colleagues never call each other directly.
    private async Task ProcessIncidentAsync(Incident incident, ResourceRequest request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.Write($"Coordinator: processing {incident.Type} {incident.ShortId} at {incident.Location}");

            await CoordinateResponseAsync(incident, request, cancellationToken);

            _logger.Write($"Coordinator: incident {incident.ShortId} resolved");
        }
        catch (OperationCanceledException)
        {
            _logger.Write($"Coordinator: incident {incident.ShortId} processing cancelled");
        }
        finally
        {
            lock (_syncRoot)
            {
                Release(request);
                _logger.Write($"Coordinator: resources released after incident {incident.ShortId}");
                LogResources();
                ProcessWaitingQueue(cancellationToken);
            }
        }
    }

    private async Task CoordinateResponseAsync(Incident incident, ResourceRequest request, CancellationToken cancellationToken)
    {
        EnsureServicesRegistered();

        if (request.NeedsTrafficControl)
        {
            await _trafficControl!.ClearRoutesAsync(incident, cancellationToken);
        }

        if (request.NeedsUtilityService)
        {
            await _utilityService!.IsolateUtilitiesAsync(incident, cancellationToken);
        }

        var tasks = new List<Task>();

        if (request.PoliceUnits > 0)
        {
            tasks.Add(_police!.SecureSceneAsync(incident, request.PoliceUnits, cancellationToken));
        }

        if (request.Ambulances > 0)
        {
            tasks.Add(_ambulance!.DispatchTeamAsync(incident, request.Ambulances, cancellationToken));
        }

        if (request.FireCrews > 0)
        {
            tasks.Add(incident.Type == IncidentType.GasLeak
                ? _fireDepartment!.InspectGasLeakAsync(incident, request.FireCrews, cancellationToken)
                : _fireDepartment!.RespondToFireAsync(incident, request.FireCrews, cancellationToken));
        }

        await Task.WhenAll(tasks);
    }

    private void ProcessWaitingQueue(CancellationToken cancellationToken)
    {
        if (_waitingIncidents.Count == 0)
        {
            return;
        }

        var deferred = new Queue<Incident>();

        while (_waitingIncidents.Count > 0)
        {
            var incident = _waitingIncidents.Dequeue();
            var request = BuildResourceRequest(incident);

            if (CanAllocate(request))
            {
                _logger.Write($"Coordinator: queued incident {incident.ShortId} is ready for dispatch");
                Allocate(request);
                StartIncidentProcessing(incident, request, cancellationToken);
                continue;
            }

            deferred.Enqueue(incident);
        }

        while (deferred.Count > 0)
        {
            _waitingIncidents.Enqueue(deferred.Dequeue());
        }
    }

    private ResourceRequest BuildResourceRequest(Incident incident)
    {
        return incident.Type switch
        {
            IncidentType.Accident => incident.Priority >= IncidentPriority.High
                ? new ResourceRequest(PoliceUnits: 2, Ambulances: 2, FireCrews: 1, NeedsTrafficControl: true, NeedsUtilityService: false)
                : new ResourceRequest(PoliceUnits: 1, Ambulances: 1, FireCrews: 0, NeedsTrafficControl: true, NeedsUtilityService: false),

            IncidentType.Fire => incident.Priority == IncidentPriority.Critical
                ? new ResourceRequest(PoliceUnits: 1, Ambulances: 1, FireCrews: 2, NeedsTrafficControl: true, NeedsUtilityService: true)
                : new ResourceRequest(PoliceUnits: 1, Ambulances: 0, FireCrews: 1, NeedsTrafficControl: true, NeedsUtilityService: true),

            IncidentType.GasLeak => incident.Priority >= IncidentPriority.High
                ? new ResourceRequest(PoliceUnits: 2, Ambulances: 1, FireCrews: 1, NeedsTrafficControl: true, NeedsUtilityService: true)
                : new ResourceRequest(PoliceUnits: 1, Ambulances: 0, FireCrews: 1, NeedsTrafficControl: true, NeedsUtilityService: true),

            IncidentType.MedicalEmergency => incident.Priority == IncidentPriority.Critical
                ? new ResourceRequest(PoliceUnits: 1, Ambulances: 2, FireCrews: 0, NeedsTrafficControl: true, NeedsUtilityService: false)
                : new ResourceRequest(PoliceUnits: 0, Ambulances: 1, FireCrews: 0, NeedsTrafficControl: false, NeedsUtilityService: false),

            _ => throw new ArgumentOutOfRangeException(nameof(incident), incident.Type, "Unknown incident type.")
        };
    }

    private bool CanAllocate(ResourceRequest request)
    {
        return _policeUnits.CanAcquire(request.PoliceUnits)
            && _ambulances.CanAcquire(request.Ambulances)
            && _fireCrews.CanAcquire(request.FireCrews);
    }

    private void Allocate(ResourceRequest request)
    {
        _policeUnits.Acquire(request.PoliceUnits);
        _ambulances.Acquire(request.Ambulances);
        _fireCrews.Acquire(request.FireCrews);
    }

    private void Release(ResourceRequest request)
    {
        _policeUnits.Release(request.PoliceUnits);
        _ambulances.Release(request.Ambulances);
        _fireCrews.Release(request.FireCrews);
    }

    private void StartIncidentProcessing(Incident incident, ResourceRequest request, CancellationToken cancellationToken)
    {
        var task = Task.Run(() => ProcessIncidentAsync(incident, request, cancellationToken), cancellationToken);
        _activeIncidents.Add(task);
    }

    // Queue<T> is preserved as the storage type, while reordering keeps critical incidents closer to the front.
    private void EnqueueByPriority(Incident incident)
    {
        var ordered = _waitingIncidents
            .Append(incident)
            .OrderByDescending(item => item.Priority)
            .ThenBy(item => item.Timestamp)
            .ToArray();

        _waitingIncidents.Clear();

        foreach (var item in ordered)
        {
            _waitingIncidents.Enqueue(item);
        }
    }

    private void LogResources()
    {
        _logger.Write(
            $"Coordinator: resources police {_policeUnits.Available}/{_policeUnits.Capacity}, " +
            $"ambulance {_ambulances.Available}/{_ambulances.Capacity}, " +
            $"fire {_fireCrews.Available}/{_fireCrews.Capacity}, queue {_waitingIncidents.Count}");
    }

    private void EnsureServicesRegistered()
    {
        if (_police is null
            || _ambulance is null
            || _fireDepartment is null
            || _trafficControl is null
            || _utilityService is null)
        {
            throw new InvalidOperationException("All emergency services must be registered before processing incidents.");
        }
    }
}
