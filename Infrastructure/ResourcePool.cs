namespace Dispatch.Infrastructure;

public sealed class ResourcePool
{
    public ResourcePool(string name, int capacity)
    {
        Name = name;
        Capacity = capacity;
        Available = capacity;
    }

    public string Name { get; }

    public int Capacity { get; }

    public int Available { get; private set; }

    public bool CanAcquire(int amount) => amount <= Available;

    public void Acquire(int amount)
    {
        if (!CanAcquire(amount))
        {
            throw new InvalidOperationException($"Not enough {Name} resources.");
        }

        Available -= amount;
    }

    public void Release(int amount)
    {
        Available = Math.Min(Capacity, Available + amount);
    }
}
