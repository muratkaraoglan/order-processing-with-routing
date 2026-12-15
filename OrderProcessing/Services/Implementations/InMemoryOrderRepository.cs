using OrderProcessing.Models;
using OrderProcessing.Services.Interfaces;

namespace OrderProcessing.Services.Implementations;

/// <summary>
/// In-memory order repository.
/// Demonstrates Singleton lifetime - same instance shared across all requests.
/// </summary>
public class InMemoryOrderRepository : IOrderRepository
{
    private readonly List<OrderResult> orders = new();
    private int nextOrderId = 1;

    /// <summary>
    /// Saves an order result asynchronously to the in-memory collection.
    /// Assigns a monotonically increasing <see cref="OrderResult.Id"/> starting at 1.
    /// </summary>
    /// <param name="order">The order result to save.</param>
    /// <returns>The saved order with its assigned identifier.</returns>
    public Task<OrderResult> SaveAsync(OrderResult order)
    {
        var stored = order with { Id = this.nextOrderId++ };
        this.orders.Add(stored);
        return Task.FromResult(stored);
    }

    /// <summary>
    /// Gets all saved order results from the in-memory collection.
    /// </summary>
    /// <returns>A read-only list of all order results.</returns>
    public IReadOnlyList<OrderResult> GetAll() => this.orders.AsReadOnly();

    /// <summary>
    /// Gets an order result by its persisted identifier.
    /// </summary>
    /// <param name="id">The order ID (<see cref="OrderResult.Id"/>).</param>
    /// <returns>The order result if found, null otherwise.</returns>
    public OrderResult? GetById(int id)
    {
        return this.orders.FirstOrDefault(o => o.Id == id);
    }

    /// <summary>
    /// Clears all orders from the repository.
    /// This method is primarily for testing purposes.
    /// </summary>
    public void Clear()
    {
        this.orders.Clear();
        this.nextOrderId = 1;
    }
}
