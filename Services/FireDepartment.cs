using Dispatch.Infrastructure;
using Dispatch.Mediators;
using Dispatch.Models;

namespace Dispatch.Services;

public sealed class FireDepartment : EmergencyService
{
    public FireDepartment(IEmergencyMediator mediator, DispatchLogger logger)
        : base(mediator, logger)
    {
    }

    public override string Name => "Fire Department";

    public Task ReportFireAsync(string location, string description, IncidentPriority priority)
    {
        var incident = new Incident
        {
            Type = IncidentType.Fire,
            Priority = priority,
            Location = location,
            Description = description
        };

        return NotifyAsync("FIRE", incident);
    }

    public async Task RespondToFireAsync(Incident incident, int crews, CancellationToken cancellationToken)
    {
        await SimulateWorkAsync($"{crews} crew(s) responding to {incident.Location}", 1300, cancellationToken);
        await SimulateWorkAsync($"fire hazard contained for incident {incident.ShortId}", 1100, cancellationToken);
    }

    public async Task InspectGasLeakAsync(Incident incident, int crews, CancellationToken cancellationToken)
    {
        await SimulateWorkAsync($"{crews} crew(s) checking explosion risk at {incident.Location}", 1000, cancellationToken);
        await SimulateWorkAsync($"gas leak area ventilated for incident {incident.ShortId}", 900, cancellationToken);
    }
}
