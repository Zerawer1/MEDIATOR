namespace Dispatch.Infrastructure;

public sealed class DispatchLogger
{
    private readonly object _syncRoot = new();

    public void Write(string message)
    {
        lock (_syncRoot)
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
        }
    }
}
