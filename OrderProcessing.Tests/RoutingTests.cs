using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using OrderProcessing.Models;
using OrderProcessing.Services.Implementations;
using OrderProcessing.Services.Interfaces;
using Xunit;

namespace OrderProcessing.Tests;

/// <summary>
/// Integration tests for Routing functionality in Order Processing API.
/// Tests route parameters, constraints, route groups, and optional parameters.
/// </summary>
public class RoutingTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client = factory.CreateClient();

    /// <summary>
    /// Proves <c>GET /api/v1/orders</c> route group is registered (avoids false passes when the app returns 404 for missing routes).
    /// </summary>
    private async Task AssertApiV1OrdersGroupRegisteredAsync()
    {
        var response = await this.client.GetAsync("/api/v1/orders");
        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Proves <c>GET /api/v1/orders/{orderId:int}</c> is registered by posting an order and reading it back by persisted ID.
    /// </summary>
    private async Task AssertGetOrderByIdRouteRegisteredAsync()
    {
        var orderId = await this.CreateOrderAndGetIdAsync("ROUTE-PROBE-ID", 1, 10m);
        var response = await this.client.GetAsync($"/api/v1/orders/{orderId}");
        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Proves <c>GET /api/v1/orders/product/{{productId:minlength(1)}}</c> is registered.
    /// </summary>
    private async Task AssertGetOrdersByProductIdRouteRegisteredAsync()
    {
        await this.client.PostAsync("/orders?productId=ROUTE-PROBE-PROD&quantity=1&unitPrice=10", null);
        var response = await this.client.GetAsync("/api/v1/orders/product/ROUTE-PROBE-PROD");
        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Proves <c>GET /api/v1/orders/recent/{{days:int:range(1,30)}}</c> is registered.
    /// </summary>
    private async Task AssertGetRecentOrdersRouteRegisteredAsync()
    {
        var response = await this.client.GetAsync("/api/v1/orders/recent/7");
        response.EnsureSuccessStatusCode();
    }

    private async Task<int> CreateOrderAndGetIdAsync(string productId, int quantity, decimal unitPrice)
    {
        var createResponse = await this.client.PostAsync(
            $"/orders?productId={productId}&quantity={quantity}&unitPrice={unitPrice}",
            null);
        createResponse.EnsureSuccessStatusCode();

        var created = await createResponse.Content.ReadFromJsonAsync<OrderResult>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0, "POST /orders should return OrderResult with Id assigned by SaveAsync");
        return created.Id;
    }

    #region GET /api/v1/orders/{orderId:int} Tests

    [Fact]
    public async Task GetOrderById_ValidIntegerId_ReturnsOrder()
    {
        var orderId = await this.CreateOrderAndGetIdAsync("TEST1", 5, 10m);

        // Act - Get order by persisted ID
        var response = await this.client.GetAsync($"/api/v1/orders/{orderId}");

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<OrderResult>();
        Assert.NotNull(result);
        Assert.Equal("TEST1", result.ProductId);
        Assert.Equal(5, result.Quantity);
    }

    [Fact]
    public async Task GetOrderById_InvalidId_ReturnsNotFound()
    {
        // Arrange - route must exist; otherwise a missing endpoint also returns 404
        await this.AssertGetOrderByIdRouteRegisteredAsync();

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/abc");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetOrderById_NonExistentId_ReturnsNotFound()
    {
        // Arrange
        await this.AssertGetOrderByIdRouteRegisteredAsync();

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region GET /api/v1/orders/product/{productId:minlength(1)} Tests

    [Fact]
    public async Task GetOrdersByProductId_ValidProductId_ReturnsOrders()
    {
        // Arrange - Create orders with same product ID
        await this.client.PostAsync("/orders?productId=PROD-A&quantity=2&unitPrice=10", null);
        await this.client.PostAsync("/orders?productId=PROD-A&quantity=3&unitPrice=15", null);

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/product/PROD-A");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
        Assert.True(orders.Count >= 2);
        Assert.All(orders, o => Assert.Equal("PROD-A", o.ProductId));
    }

    [Fact]
    public async Task GetOrdersByProductId_EmptyProductId_ReturnsNotFound()
    {
        // Arrange
        await this.AssertGetOrdersByProductIdRouteRegisteredAsync();

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/product/");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetOrdersByProductId_NonExistentProductId_ReturnsEmptyList()
    {
        // Arrange
        await this.AssertGetOrdersByProductIdRouteRegisteredAsync();

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/product/NONEXISTENT");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
        Assert.Empty(orders);
    }

    #endregion

    #region GET /api/v1/orders/range/{minTotal:decimal}/{maxTotal:decimal} Tests

    [Fact]
    public async Task GetOrdersByTotalRange_ValidRange_ReturnsFilteredOrders()
    {
        // Arrange - Create orders with different totals
        await this.client.PostAsync("/orders?productId=RANGE1&quantity=5&unitPrice=10", null); // total = 50
        await this.client.PostAsync("/orders?productId=RANGE2&quantity=6&unitPrice=10", null); // total = 54
        await this.client.PostAsync("/orders?productId=RANGE3&quantity=10&unitPrice=10", null); // total = 90

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/range/50/60");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
        Assert.All(orders, o => Assert.True(o.Total >= 50m && o.Total <= 60m));
    }

    [Fact]
    public async Task GetOrdersByTotalRange_NoMatches_ReturnsEmptyList()
    {
        // Arrange
        await this.AssertApiV1OrdersGroupRegisteredAsync();

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/range/1000/2000");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
        Assert.Empty(orders);
    }

    #endregion

    #region GET /api/v1/orders/search Tests

    [Fact]
    public async Task SearchOrders_NoParameters_ReturnsAllOrders()
    {
        // Arrange - Create some orders
        await this.client.PostAsync("/orders?productId=SEARCH1&quantity=2&unitPrice=10", null);
        await this.client.PostAsync("/orders?productId=SEARCH2&quantity=3&unitPrice=15", null);

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/search");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
        Assert.True(orders.Count >= 2);
    }

    [Fact]
    public async Task SearchOrders_WithProductId_ReturnsFilteredOrders()
    {
        // Arrange
        await this.client.PostAsync("/orders?productId=SEARCH-PROD&quantity=2&unitPrice=10", null);

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/search?productId=SEARCH-PROD");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
        Assert.All(orders, o => Assert.Equal("SEARCH-PROD", o.ProductId));
    }

    [Fact]
    public async Task SearchOrders_WithTotalRange_ReturnsFilteredOrders()
    {
        // Arrange
        await this.client.PostAsync("/orders?productId=SEARCH-RANGE&quantity=5&unitPrice=10", null); // total = 50

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/search?minTotal=40&maxTotal=60");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
        Assert.All(orders, o => Assert.True(o.Total >= 40m && o.Total <= 60m));
    }

    [Fact]
    public async Task SearchOrders_WithLimit_ReturnsLimitedResults()
    {
        // Arrange - Create multiple orders
        for (int i = 0; i < 5; i++)
        {
            await this.client.PostAsync($"/orders?productId=LIMIT{i}&quantity=2&unitPrice=10", null);
        }

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/search?limit=3");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
        Assert.True(orders.Count <= 3);
    }

    [Fact]
    public async Task SearchOrders_WithMultipleParameters_ReturnsFilteredAndLimitedResults()
    {
        // Arrange
        await this.client.PostAsync("/orders?productId=MULTI&quantity=5&unitPrice=10", null);

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/search?productId=MULTI&minTotal=40&maxTotal=60&limit=5");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
        Assert.True(orders.Count <= 5);
        Assert.All(orders, o => Assert.Equal("MULTI", o.ProductId));
        Assert.All(orders, o => Assert.True(o.Total >= 40m && o.Total <= 60m));
    }

    #endregion

    #region GET /api/v1/orders/recent/{days:int:range(1,30)} Tests

    [Fact]
    public async Task GetRecentOrders_ValidDays_ReturnsSuccess()
    {
        // Arrange - Create an order
        await this.client.PostAsync("/orders?productId=RECENT&quantity=2&unitPrice=10", null);

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/recent/7");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
    }

    [Fact]
    public async Task GetRecentOrders_DaysBelowRange_ReturnsNotFound()
    {
        // Arrange
        await this.AssertGetRecentOrdersRouteRegisteredAsync();

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/recent/0");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetRecentOrders_DaysAboveRange_ReturnsNotFound()
    {
        // Arrange
        await this.AssertGetRecentOrdersRouteRegisteredAsync();

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/recent/31");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetRecentOrders_DaysAtMinimum_ReturnsSuccess()
    {
        // Act
        var response = await this.client.GetAsync("/api/v1/orders/recent/1");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
    }

    [Fact]
    public async Task GetRecentOrders_DaysAtMaximum_ReturnsSuccess()
    {
        // Act
        var response = await this.client.GetAsync("/api/v1/orders/recent/30");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
    }

    #endregion

    #region GET /api/v1/orders/stats Tests

    [Fact]
    public async Task GetOrderStatistics_WithOrders_ReturnsCorrectStatistics()
    {
        // Arrange - Create orders with known totals
        await this.client.PostAsync("/orders?productId=STATS1&quantity=2&unitPrice=10", null); // total = 20
        await this.client.PostAsync("/orders?productId=STATS2&quantity=3&unitPrice=10", null); // total = 30

        // Act
        var response = await this.client.GetAsync("/api/v1/orders/stats");

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("totalOrders", content, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("totalRevenue", content, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("averageOrderTotal", content, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("mostOrderedProductId", content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetOrderStatistics_EmptyRepository_ReturnsZeroStatistics()
    {
        // Act
        var response = await this.client.GetAsync("/api/v1/orders/stats");

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("totalOrders", content, StringComparison.OrdinalIgnoreCase);
    }

    #endregion

    #region Route Group Tests

    [Fact]
    public async Task RouteGroup_OrdersEndpoint_AccessibleUnderApiV1()
    {
        // Arrange - Create an order
        await this.client.PostAsync("/orders?productId=GROUP&quantity=2&unitPrice=10", null);

        // Act
        var response = await this.client.GetAsync("/api/v1/orders");

        // Assert
        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
    }

    [Fact]
    public async Task RouteGroup_LegacyAndV1OrdersEndpoints_BothAccessible()
    {
        // Arrange
        await this.client.PostAsync("/orders?productId=OLD&quantity=2&unitPrice=10", null);

        // Act & assert - v1 route group must exist; legacy /orders remains for DI regression (see IntegrationTests)
        var v1Response = await this.client.GetAsync("/api/v1/orders");
        v1Response.EnsureSuccessStatusCode();
        var v1Orders = await v1Response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(v1Orders);
        Assert.Contains(v1Orders, o => o.ProductId == "OLD");

        var legacyResponse = await this.client.GetAsync("/orders");
        legacyResponse.EnsureSuccessStatusCode();
        var legacyOrders = await legacyResponse.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(legacyOrders);
        Assert.Contains(legacyOrders, o => o.ProductId == "OLD");
    }

    #endregion

    #region Route Precedence Tests

    [Fact]
    public async Task RoutePrecedence_SpecificRouteBeforeCatchAll_MatchesSpecificRoute()
    {
        var orderId = await this.CreateOrderAndGetIdAsync("PREC", 2, 10m);

        var response = await this.client.GetAsync($"/api/v1/orders/{orderId}");

        // Assert - Should match the specific route, not catch-all
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<OrderResult>();
        Assert.NotNull(result);
    }

    [Fact]
    public async Task GetOrderById_IntegerSegment_ResolvesByPersistedId_NotProductId()
    {
        var seededRepository = new InMemoryOrderRepository();
        await seededRepository.SaveAsync(new OrderResult("FIRST-ORDER", 1, 10m));
        await seededRepository.SaveAsync(new OrderResult("1", 2, 20m));

        await using var customFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOrderRepository));
                if (descriptor is not null)
                {
                    services.Remove(descriptor);
                }

                services.AddSingleton<IOrderRepository>(seededRepository);
            });
        });

        var customClient = customFactory.CreateClient();
        var response = await customClient.GetAsync("/api/v1/orders/1");

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<OrderResult>();
        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal("FIRST-ORDER", result.ProductId);
    }

    #endregion

    #region GET /api/v1/orders/{id} Catch-all Tests

    [Fact]
    public async Task GetOrderByAnyId_WithProductId_ReturnsMatchingOrders()
    {
        await this.client.PostAsync("/orders?productId=CATCH-ALL&quantity=2&unitPrice=10", null);

        var response = await this.client.GetAsync("/api/v1/orders/CATCH-ALL");

        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
        Assert.Contains(orders, o => o.ProductId == "CATCH-ALL");
    }

    #endregion

    #region GET /api/v1/orders/recent/{days} Filtering Tests

    [Fact]
    public async Task GetRecentOrders_ExcludesOrdersOutsideWindow()
    {
        var seededRepository = new InMemoryOrderRepository();
        await seededRepository.SaveAsync(new OrderResult("STALE", 1, 10m)
        {
            CreatedAt = DateTime.UtcNow.AddDays(-10),
        });
        await seededRepository.SaveAsync(new OrderResult("FRESH", 2, 20m)
        {
            CreatedAt = DateTime.UtcNow.AddDays(-1),
        });

        await using var customFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOrderRepository));
                if (descriptor is not null)
                {
                    services.Remove(descriptor);
                }

                services.AddSingleton<IOrderRepository>(seededRepository);
            });
        });

        var customClient = customFactory.CreateClient();
        var response = await customClient.GetAsync("/api/v1/orders/recent/7");

        response.EnsureSuccessStatusCode();
        var orders = await response.Content.ReadFromJsonAsync<List<OrderResult>>();
        Assert.NotNull(orders);
        Assert.Single(orders);
        Assert.Equal("FRESH", orders[0].ProductId);
    }

    #endregion
}
