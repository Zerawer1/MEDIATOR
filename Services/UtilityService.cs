using Dispatch.Infrastructure;
using Dispatch.Mediators;
using Dispatch.Models;

namespace Dispatch.Services;

public sealed class UtilityService : EmergencyService
{
    public UtilityService(IEmergencyMediator mediator, DispatchLogger logger)
        : base(mediator, logger)
    {
    }

    public override string Name => "Utility Service";

    public async Task IsolateUtilitiesAsync(Incident incident, CancellationToken cancellationToken)
    {
        await SimulateWorkAsync($"gas and electricity isolation started at {incident.Location}", 900, cancellationToken);
        await SimulateWorkAsync($"utility network made safe for incident {incident.ShortId}", 800, cancellationToken);
    }
}
