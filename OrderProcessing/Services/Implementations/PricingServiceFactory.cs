using OrderProcessing.Services.Interfaces;

namespace OrderProcessing.Services.Implementations;

/// <summary>
/// Factory implementation for creating pricing services.
///
/// Tasks:
/// 1. Add field to store IServiceProvider and constructor for its injection
///
/// 2. Implement the CreatePricingService method:
///    - If serviceType is null, set default value to "standard"
///    - Use switch expression to choose implementation:
///      * "standard" → get IPricingService from serviceProvider.GetRequiredService&lt;IPricingService&gt;()
///      * "simple" → create new instance of SimplePricingService()
///      * for unknown type → throw ArgumentException with message "Unknown pricing service type: {serviceType}"
///
/// Hint: IServiceProvider is injected through constructor (DI).
/// </summary>
public class PricingServiceFactory(IServiceProvider provider) : IPricingServiceFactory
{
    public IPricingService CreatePricingService(string? serviceType = null)
    {
        serviceType ??= "standard";
        return serviceType switch
        {
            "standard" => provider.GetRequiredService<IPricingService>(),
            "simple" => new SimplePricingService(),
            _ => throw new ArgumentException("Unknown pricing service type: {serviceType}")
        };
    }
}
