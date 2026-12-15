namespace OrderProcessing.Models;

/// <summary>
/// Represents an order with product information.
/// </summary>
public record Order
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Order"/> class.
    /// </summary>
    /// <param name="productId">The unique identifier of the product.</param>
    /// <param name="quantity">The quantity of items ordered.</param>
    /// <param name="unitPrice">The price per unit.</param>
    public Order(string productId, int quantity, decimal unitPrice)
    {
        this.ProductId = productId;
        this.Quantity = quantity;
        this.UnitPrice = unitPrice;
    }

    /// <summary>
    /// Gets the unique identifier of the product.
    /// </summary>
    public string ProductId { get; init; }

    /// <summary>
    /// Gets the quantity of items ordered.
    /// </summary>
    public int Quantity { get; init; }

    /// <summary>
    /// Gets the price per unit.
    /// </summary>
    public decimal UnitPrice { get; init; }
}
