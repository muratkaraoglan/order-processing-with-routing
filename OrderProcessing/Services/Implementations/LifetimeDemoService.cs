using OrderProcessing.Services.Interfaces;

namespace OrderProcessing.Services.Implementations;

/// <summary>
/// Implementation demonstrating different lifetimes.
/// This service will be registered with different lifetimes to show the difference.
/// </summary>
public class LifetimeDemoService : ILifetimeDemoService
{
    private static int instanceCounter;

    /// <summary>
    /// Initializes a new instance of the <see cref="LifetimeDemoService"/> class.
    /// </summary>
    public LifetimeDemoService()
    {
        this.InstanceId = $"Instance-{Interlocked.Increment(ref instanceCounter)}";
        this.CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Gets the unique instance ID for this service instance.
    /// </summary>
    public string InstanceId { get; }

    /// <summary>
    /// Gets the creation timestamp in UTC.
    /// </summary>
    public DateTime CreatedAt { get; }
}

