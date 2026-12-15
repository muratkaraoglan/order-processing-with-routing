using OrderProcessing.Middleware;
using OrderProcessing.Models;
using OrderProcessing.Services.Implementations;
using OrderProcessing.Services.Interfaces;

namespace OrderProcessing;

public class Program
{
    protected Program()
    {
    }

    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
        builder.Services.AddSingleton<ILifetimeDemoService>(sp => new LifetimeDemoService());

        builder.Services.AddScoped<IOrderService, OrderService>();
        builder.Services.AddScoped<IOrderValidator, OrderValidator>();
        builder.Services.AddScoped<ILifetimeDemoService>(sp => new LifetimeDemoService());

        builder.Services.AddTransient<IPricingService, PricingService>();
        builder.Services.AddTransient<ILifetimeDemoService>(sp => new LifetimeDemoService());

        builder.Services.AddSingleton<IPricingServiceFactory, PricingServiceFactory>();

        var app = builder.Build();

        app.UseDependencyInjectionDemo();

        app.MapPost("/orders", async (string productId, int quantity, decimal unitPrice, IOrderService orderService) =>
            {
                return Results.Ok(await orderService.ProcessOrderAsync(productId, quantity, unitPrice));
            })
            .WithName("CreateOrder")
            .WithTags("Orders");

        app.MapGet("/orders", (IOrderRepository repository) =>
            {
                return Results.Ok(repository.GetAll());
            })
            .WithName("GetAllOrders")
            .WithTags("Orders");

        app.MapGet("/di-demo", (IEnumerable<ILifetimeDemoService> services) =>
            {
                var instances = services.ToArray();

                var singletonService = instances[0];
                var scopedService = instances[1];
                var transientService = instances[2];

                return Results.Ok(new
                {
                    message = "Dependency Injection Lifetime Demonstration",
                    singleton =
                        new { instanceId = singletonService.InstanceId, createdAt = singletonService.CreatedAt },
                    scoped = new { instanceId = scopedService.InstanceId, createdAt = scopedService.CreatedAt },
                    transient =
                        new { instanceId = transientService.InstanceId, createdAt = transientService.CreatedAt },
                    explanation = new
                    {
                        singleton = "One instance for the entire application lifetime",
                        scoped = "One instance per HTTP request",
                        transient = "New instance every time it's requested"
                    }
                });
            })
            .WithName("DependencyInjectionDemo")
            .WithTags("DI Demo");

        app.MapGet("/factory-demo", GetFactoryDemo)
            .WithName("FactoryDemo")
            .WithTags("DI Demo");

        const string ordersApiV1 = "Orders API v1";

        var ordersGroup = app.MapGroup("/api/v1/orders")
            .WithTags(ordersApiV1);

        ordersGroup.MapPost(string.Empty, async (
                    string productId,
                    int quantity,
                    decimal unitPrice,
                    IOrderService orderService) =>
                Results.Ok(await orderService.ProcessOrderAsync(productId, quantity, unitPrice)))
            .WithName("CreateOrderV1")
            .WithTags(ordersApiV1);

        ordersGroup.MapGet(
                string.Empty,
                (IOrderRepository repository) => Results.Ok(repository.GetAll()))
            .WithName("GetAllOrdersV1")
            .WithTags(ordersApiV1);

        ordersGroup.MapGet("/{orderId:int}", GetOrderById)
            .WithName("GetOrderById")
            .WithTags(ordersApiV1);

        ordersGroup.MapGet("/product/{productId:minlength(1)}", (string productId, IOrderRepository repository) =>
            {
                var orders = repository.GetAll()
                    .Where(o => o.ProductId == productId)
                    .ToList();
                return Results.Ok(orders);
            })
            .WithName("GetOrdersByProductId")
            .WithTags(ordersApiV1);

        ordersGroup.MapGet(
                "range/{minTotal:decimal}/{maxTotal:decimal}",
                GetOrdersByTotalRange)
            .WithName("GetOrdersByTotalRange")
            .WithTags(ordersApiV1);

        ordersGroup.MapGet("/search", SearchOrders)
            .WithName("SearchOrders")
            .WithTags(ordersApiV1);

        ordersGroup.MapGet("/recent/{days:int:range(1,30)}", (int days, IOrderRepository repository) =>
            {
                var orders = repository.GetAll()
                    .Where(o => o.CreatedAt >= DateTime.UtcNow.AddDays(-days))
                    .ToList();
                return Results.Ok(orders);
            })
            .WithName("GetRecentOrders")
            .WithTags(ordersApiV1);

        ordersGroup.MapGet("/stats", (IOrderRepository repository) =>
            {
                var orders = repository.GetAll();

                var totalOrders = orders.Count;

                var totalRevenue = orders.Sum(o => o.Total);

                var averageOrderTotal = totalOrders > 0 ? totalRevenue / totalOrders : 0;

                var mostOrderedProductId = orders
                    .GroupBy(o => o.ProductId)
                    .OrderByDescending(g => g.Sum(o => o.Quantity))
                    .Select(g => g.Key)
                    .FirstOrDefault() ?? string.Empty;

                return Results.Ok(new
                {
                    totalOrders, totalRevenue, averageOrderTotal, mostOrderedProductId,
                });
            })
            .WithName("GetOrderStatistics")
            .WithTags(ordersApiV1);

        ordersGroup.MapGet("/{id}", (string id, IOrderRepository repository) =>
            {
                if (int.TryParse(id, out var orderId))
                {
                    var order = repository.GetById(orderId);
                    return order is not null ? Results.Ok(order) : Results.NotFound();
                }

                var ordersByProduct = repository.GetAll()
                    .Where(o => o.ProductId == id)
                    .ToList();

                return ordersByProduct.Count > 0 ? Results.Ok(ordersByProduct) : Results.NotFound();
            }).WithName("GetOrderByAnyId")
            .WithTags(ordersApiV1);

        app.Run();
    }

    private static IResult GetFactoryDemo(
        IPricingServiceFactory factory,
        decimal price,
        int quantity,
        string? serviceType)
    {
        var service = factory.CreatePricingService(serviceType);
        var total = service.CalculateTotal(price, quantity);

        return Results.Ok(new
        {
            message = "Factory Pattern Demonstration",
            serviceType = serviceType ?? "standard",
            price,
            quantity,
            total,
            explanation = GetPricingExplanation(serviceType)
        });
    }

    private static string GetPricingExplanation(string? serviceType)
    {
        return serviceType == "standard"
            ? "Standard service applies discount for quantities > 5"
            : "Simple service calculates total without discount";
    }

    private static IResult GetOrderById(
        int orderId,
        IOrderRepository repository)
    {
        var order = repository.GetById(orderId);

        return order is not null
            ? Results.Ok(order)
            : Results.NotFound();
    }

    private static IResult GetOrdersByTotalRange(
        decimal minTotal,
        decimal maxTotal,
        IOrderRepository repository)
    {
        return Results.Ok(
            repository.GetAll()
                .Where(o => o.Total >= minTotal && o.Total <= maxTotal)
                .ToList());
    }

    private static IResult SearchOrders(
        string? productId,
        decimal? minTotal,
        decimal? maxTotal,
        int? limit,
        IOrderRepository repository)
    {
        var orders = repository.GetAll().AsEnumerable();

        orders = FilterByProductId(orders, productId);
        orders = FilterByMinTotal(orders, minTotal);
        orders = FilterByMaxTotal(orders, maxTotal);
        orders = ApplyLimit(orders, limit);

        return Results.Ok(orders.ToList());
    }

    private static IEnumerable<OrderResult> FilterByProductId(
        IEnumerable<OrderResult> orders,
        string? productId)
    {
        return string.IsNullOrEmpty(productId)
            ? orders
            : orders.Where(o => o.ProductId == productId);
    }

    private static IEnumerable<OrderResult> FilterByMinTotal(
        IEnumerable<OrderResult> orders,
        decimal? minTotal)
    {
        return minTotal.HasValue
            ? orders.Where(o => o.Total >= minTotal.Value)
            : orders;
    }

    private static IEnumerable<OrderResult> FilterByMaxTotal(
        IEnumerable<OrderResult> orders,
        decimal? maxTotal)
    {
        return maxTotal.HasValue
            ? orders.Where(o => o.Total <= maxTotal.Value)
            : orders;
    }

    private static IEnumerable<OrderResult> ApplyLimit(
        IEnumerable<OrderResult> orders,
        int? limit)
    {
        return limit is > 0
            ? orders.Take(limit.Value)
            : orders;
    }
}
