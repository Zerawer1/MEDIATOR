namespace Dispatch.Models;

public sealed class Incident
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public IncidentType Type { get; init; }

    public IncidentPriority Priority { get; init; }

    public string Location { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public DateTime Timestamp { get; init; } = DateTime.Now;

    public string ShortId => Id.ToString("N")[..6].ToUpperInvariant();
}
