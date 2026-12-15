namespace OrderProcessing.Models;

/// <summary>
/// Represents the result of processing an order.
/// </summary>
public record OrderResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OrderResult"/> class.
    /// </summary>
    /// <param name="productId">The unique identifier of the product.</param>
    /// <param name="quantity">The quantity of items ordered.</param>
    /// <param name="total">The total price after calculations (including discounts if applicable).</param>
    public OrderResult(string productId, int quantity, decimal total)
    {
        this.ProductId = productId;
        this.Quantity = quantity;
        this.Total = total;
        this.CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Gets the persisted order identifier (assigned by <see cref="Services.Implementations.InMemoryOrderRepository"/> on save).
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Gets the unique identifier of the product.
    /// </summary>
    public string ProductId { get; init; }

    /// <summary>
    /// Gets the quantity of items ordered.
    /// </summary>
    public int Quantity { get; init; }

    /// <summary>
    /// Gets the total price after calculations (including discounts if applicable).
    /// </summary>
    public decimal Total { get; init; }

    /// <summary>
    /// Gets the UTC timestamp when the order was created (set in the constructor).
    /// </summary>
    public DateTime CreatedAt { get; init; }
}
