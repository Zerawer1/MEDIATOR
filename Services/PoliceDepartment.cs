using Dispatch.Infrastructure;
using Dispatch.Mediators;
using Dispatch.Models;

namespace Dispatch.Services;

public sealed class PoliceDepartment : EmergencyService
{
    public PoliceDepartment(IEmergencyMediator mediator, DispatchLogger logger)
        : base(mediator, logger)
    {
    }

    public override string Name => "Police Department";

    public Task ReportAccidentAsync(string location, string description, IncidentPriority priority)
    {
        var incident = new Incident
        {
            Type = IncidentType.Accident,
            Priority = priority,
            Location = location,
            Description = description
        };

        return NotifyAsync("ACCIDENT", incident);
    }

    public Task ReportGasLeakAsync(string location, string description, IncidentPriority priority)
    {
        var incident = new Incident
        {
            Type = IncidentType.GasLeak,
            Priority = priority,
            Location = location,
            Description = description
        };

        return NotifyAsync("GAS_LEAK", incident);
    }

    public async Task SecureSceneAsync(Incident incident, int units, CancellationToken cancellationToken)
    {
        await SimulateWorkAsync($"{units} unit(s) securing scene at {incident.Location}", 900, cancellationToken);
        await SimulateWorkAsync($"roads blocked and perimeter ready for incident {incident.ShortId}", 700, cancellationToken);
    }
}
