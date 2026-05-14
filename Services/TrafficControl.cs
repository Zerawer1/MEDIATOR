using Dispatch.Infrastructure;
using Dispatch.Mediators;
using Dispatch.Models;

namespace Dispatch.Services;

public sealed class TrafficControl : EmergencyService
{
    public TrafficControl(IEmergencyMediator mediator, DispatchLogger logger)
        : base(mediator, logger)
    {
    }

    public override string Name => "Traffic Control";

    public async Task ClearRoutesAsync(Incident incident, CancellationToken cancellationToken)
    {
        await SimulateWorkAsync($"green corridor opened toward {incident.Location}", 700, cancellationToken);
        await SimulateWorkAsync($"detours published for incident {incident.ShortId}", 500, cancellationToken);
    }
}
