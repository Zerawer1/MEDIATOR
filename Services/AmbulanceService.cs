using Dispatch.Infrastructure;
using Dispatch.Mediators;
using Dispatch.Models;

namespace Dispatch.Services;

public sealed class AmbulanceService : EmergencyService
{
    public AmbulanceService(IEmergencyMediator mediator, DispatchLogger logger)
        : base(mediator, logger)
    {
    }

    public override string Name => "Ambulance Service";

    public Task ReportMedicalEmergencyAsync(string location, string description, IncidentPriority priority)
    {
        var incident = new Incident
        {
            Type = IncidentType.MedicalEmergency,
            Priority = priority,
            Location = location,
            Description = description
        };

        return NotifyAsync("MEDICAL_EMERGENCY", incident);
    }

    public async Task DispatchTeamAsync(Incident incident, int ambulances, CancellationToken cancellationToken)
    {
        await SimulateWorkAsync($"{ambulances} ambulance(s) dispatched to {incident.Location}", 1200, cancellationToken);
        await SimulateWorkAsync($"medical triage completed for incident {incident.ShortId}", 900, cancellationToken);
    }
}
