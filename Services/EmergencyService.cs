using Dispatch.Infrastructure;
using Dispatch.Mediators;
using Dispatch.Models;

namespace Dispatch.Services;

public abstract class EmergencyService
{
    protected EmergencyService(IEmergencyMediator mediator, DispatchLogger logger)
    {
        Mediator = mediator;
        Logger = logger;
    }

    public abstract string Name { get; }

    protected IEmergencyMediator Mediator { get; }

    protected DispatchLogger Logger { get; }

    protected Task NotifyAsync(string eventType, Incident incident, CancellationToken cancellationToken = default)
    {
        return Mediator.NotifyAsync(this, eventType, incident, cancellationToken);
    }

    protected async Task SimulateWorkAsync(string action, int milliseconds, CancellationToken cancellationToken)
    {
        Logger.Write($"{Name}: {action}");
        await Task.Delay(milliseconds, cancellationToken);
    }
}
