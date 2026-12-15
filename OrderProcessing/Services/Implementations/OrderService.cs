using OrderProcessing.Models;
using OrderProcessing.Services.Interfaces;

namespace OrderProcessing.Services.Implementations;

/// <summary>
/// Order processing service.
/// Tasks:
/// 1. Add private readonly fields and a constructor with dependency injection:
///    - IPricingService (for calculating total price)
///    - IOrderRepository (for saving orders)
///    - IOrderValidator (for order validation)
///
/// 2. Implement ProcessOrderAsync:
///    - Validate order using validator.Validate()
///    - If validation fails, throw ArgumentException with error message
///    - Calculate total using pricingService.CalculateTotal()
///    - Create OrderResult with productId, quantity, and calculated total (CreatedAt is set in the constructor)
///    - Save via repository.SaveAsync and return the saved result (repository assigns OrderResult.Id)
///
/// Hint: Use constructor injection for dependencies (constructor injection).
/// </summary>
public class OrderService(IPricingService pricingService, IOrderRepository repository, IOrderValidator validator)
    : IOrderService
{
    public Task<OrderResult> ProcessOrderAsync(string productId, int quantity, decimal unitPrice)
    {
        var (isValid, error) = validator.Validate(productId, quantity, unitPrice);

        if (!isValid)
        {
            throw new ArgumentException(error);
        }

        return this.ProcessOrderInternalAsync(productId, quantity, unitPrice);
    }

    private async Task<OrderResult> ProcessOrderInternalAsync(string productId, int quantity, decimal unitPrice)
    {
        var total = pricingService.CalculateTotal(unitPrice, quantity);

        var orderResult = new OrderResult(productId, quantity, total);

        return await repository.SaveAsync(orderResult);
    }
}
