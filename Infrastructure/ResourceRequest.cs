namespace Dispatch.Infrastructure;

public sealed record ResourceRequest(
    int PoliceUnits,
    int Ambulances,
    int FireCrews,
    bool NeedsTrafficControl,
    bool NeedsUtilityService);
