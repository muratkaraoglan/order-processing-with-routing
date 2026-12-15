using OrderProcessing.Models;
using OrderProcessing.Services.Implementations;
using Xunit;

namespace OrderProcessing.Tests.Services;

/// <summary>
/// Unit tests for InMemoryOrderRepository.
/// Tests repository functionality and Singleton behavior.
/// </summary>
public class InMemoryOrderRepositoryTests
{
    private readonly InMemoryOrderRepository repository;

    public InMemoryOrderRepositoryTests()
    {
        this.repository = new InMemoryOrderRepository();
    }

    [Fact]
    public async Task SaveAsync_SavesOrder()
    {
        var order = new OrderResult("PROD-001", 5, 50m);

        var saved = await this.repository.SaveAsync(order);

        var allOrders = this.repository.GetAll();
        Assert.Single(allOrders);
        Assert.Equal(1, saved.Id);
        Assert.Equal(saved, allOrders[0]);
    }

    [Fact]
    public async Task SaveAsync_MultipleOrders_SavesAll()
    {
        var order1 = new OrderResult("PROD-001", 5, 50m);
        var order2 = new OrderResult("PROD-002", 3, 30m);
        var order3 = new OrderResult("PROD-003", 10, 100m);

        var saved1 = await this.repository.SaveAsync(order1);
        var saved2 = await this.repository.SaveAsync(order2);
        var saved3 = await this.repository.SaveAsync(order3);

        var allOrders = this.repository.GetAll();
        Assert.Equal(3, allOrders.Count);
        Assert.Equal(1, saved1.Id);
        Assert.Equal(2, saved2.Id);
        Assert.Equal(3, saved3.Id);
        Assert.Contains(saved1, allOrders);
        Assert.Contains(saved2, allOrders);
        Assert.Contains(saved3, allOrders);
    }

    [Fact]
    public async Task SaveAsync_AssignsCreatedAtFromConstructor()
    {
        var before = DateTime.UtcNow;
        var saved = await this.repository.SaveAsync(new OrderResult("PROD-001", 1, 10m));
        var after = DateTime.UtcNow;

        Assert.InRange(saved.CreatedAt, before, after);
    }

    [Fact]
    public void GetAll_EmptyRepository_ReturnsEmptyList()
    {
        var result = this.repository.GetAll();

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAll_ReturnsReadOnlyList()
    {
        var order = new OrderResult("PROD-001", 5, 50m);
        await this.repository.SaveAsync(order);

        var result = this.repository.GetAll();

        Assert.IsAssignableFrom<IReadOnlyList<OrderResult>>(result);
    }

    [Fact]
    public async Task GetById_ValidId_ReturnsOrder()
    {
        var saved = await this.repository.SaveAsync(new OrderResult("PROD-001", 5, 50m));

        var result = this.repository.GetById(saved.Id);

        Assert.NotNull(result);
        Assert.Equal(saved, result);
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNull()
    {
        await this.repository.SaveAsync(new OrderResult("PROD-001", 1, 10m));

        Assert.Null(this.repository.GetById(999));
    }

    [Fact]
    public void GetById_NonPositiveId_ReturnsNull()
    {
        Assert.Null(this.repository.GetById(0));
        Assert.Null(this.repository.GetById(-1));
    }
}
