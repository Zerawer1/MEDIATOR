using Dispatch.Models;
using Dispatch.Services;

namespace Dispatch.Mediators;

public interface IEmergencyMediator
{
    void RegisterService(EmergencyService service);

    Task NotifyAsync(object sender, string eventType, Incident incident, CancellationToken cancellationToken = default);
}
