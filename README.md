# Order Processing: ASP.NET Core Routing

Intermediate level task for route parameters, constraints, route groups, and query filters.

**Estimated time:** ~3 hours (after completed **Dependency Injection** assignment).

Requires [.NET 10.0 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) or later.

## Prerequisites

- Completed **Order Processing: Dependency Injection in ASP.NET Core**
- ASP.NET Core route parameters, constraints, and route groups

Builds on the DI assignment in the **Order Processing** series (same `OrderProcessing` project; the DI README defines baseline services, `OrderResult`, and `/orders` endpoints).

## Scope

| Area | Location | Status |
|------|----------|--------|
| Models, `SaveAsync` / `GetAll`, middleware, demo services | `InMemoryOrderRepository`, `Models/`, `Middleware/`, etc. | **Provided — do not rewrite** |
| DI (assignment 1) | `OrderValidator`, `PricingService`, `PricingServiceFactory`, `OrderService`, DI section of `Program.cs` | **Stub** — complete DI first |
| Repository lookup | `InMemoryOrderRepository.GetById` | **Stub** (`NotImplementedException`) |
| Routing | `Program.cs` — route group and endpoints below | **You implement** |

Append routing in `Program.cs` **after** DI service registration, middleware, and baseline endpoints. Do not break DI regression tests. Copy a completed `OrderProcessing/` from the DI repo, or finish DI TODOs here first — this repo ships **stubs**, not a full DI solution.

### Project Structure

```
routing/
|-- OrderProcessing/
|   |-- Models/
|   |-- Services/
|   |-- Middleware/
|   |-- api.http
|   |-- Program.cs          # DI endpoints + routing TODOs
|-- OrderProcessing.Tests/
|-- OrderProcessing.slnx
```

The test project references `OrderProcessing.csproj`; types live under the `OrderProcessing` namespace.

## AutoCode contract

| Rule | Value |
|------|--------|
| Route group | `/api/v1/orders`, tag **`Orders API v1`** |
| Primary `.WithName(...)` | On **`/api/v1/orders/...`** routes only |
| Legacy `/orders/...` | Optional; use names like `GetOrderByIdLegacy` |
| Route order | Specific routes before catch-all `GET /{id}` |
| Method injection | `IOrderRepository` / `IOrderService` in handlers (same as DI) |
| Success | **200 OK** |
| Not found / constraint violation | **404 Not Found** on routing endpoints |
| Invalid `POST /orders` | **500** until Error Handling assignment |

### Group endpoints (`/api/v1/orders`)

| Route | `.WithName` | `.WithTags` | Behavior |
|-------|-------------|-------------|----------|
| `POST ""` | `CreateOrderV1`* | `Orders API v1` | Same as `POST /orders` |
| `GET ""` | `GetAllOrdersV1`* | `Orders API v1` | Same as `GET /orders` |
| `GET /{orderId:int}` | **`GetOrderById`** | `Orders API v1` | `GetById(orderId)` → 200 or 404 |
| `GET /product/{productId:minlength(1)}` | **`GetOrdersByProductId`** | `Orders API v1` | Filter by `ProductId`; empty list → 200 |
| `GET /range/{minTotal:decimal}/{maxTotal:decimal}` | **`GetOrdersByTotalRange`** | `Orders API v1` | `Total >= minTotal && Total <= maxTotal` (inclusive) |
| `GET /search` | **`SearchOrders`** | `Orders API v1` | **Query string** (not route): `productId`, `minTotal`, `maxTotal`, `limit` (optional); inclusive range when set; `limit` only if `> 0` |
| `GET /recent/{days:int:range(1,30)}` | **`GetRecentOrders`** | `Orders API v1` | `CreatedAt >= DateTime.UtcNow.AddDays(-days)` |
| `GET /stats` | **`GetOrderStatistics`** | `Orders API v1` | Stats JSON (see Task Requirements) |
| `GET /{id}` | **`GetOrderByAnyId`** | `Orders API v1` | Catch-all — register **last** |

\*Duplicate create/list names on the group may differ; primary tested names are **`GetOrderById`**, **`GetOrdersByProductId`**, etc.

## Series foundation

### From DI (must already work)

The DI assignment README defines:

- `OrderResult` with `Id` (assigned in `SaveAsync`), `CreatedAt`, and order fields
- DI services, lifetimes, and baseline endpoints (`POST/GET /orders`, `/di-demo`, `/factory-demo`)

Do not remove or break DI behavior — routing tests include DI regression.

### Added in this task

- `InMemoryOrderRepository.GetById(int)` — lookup by persisted `OrderResult.Id`
- Route group `/api/v1/orders` and endpoints from the AutoCode table above

## Task Requirements

### 1. Implement `GetById`

Return the order with matching `OrderResult.Id`, or `null` if `id <= 0` or not found.

### 2. Route group in `Program.cs`

```csharp
var ordersGroup = app.MapGroup("/api/v1/orders").WithTags("Orders API v1");
```

Register group endpoints from the **AutoCode contract** table. Register specific routes (`{orderId:int}`, `/search`, `/stats`, `/recent/...`) **before** the catch-all.

**`/stats` JSON** (camelCase): `totalOrders`, `totalRevenue` (sum of `Total`), `averageOrderTotal` (`totalRevenue / totalOrders`, or `0` if empty), `mostOrderedProductId` (product with highest total `Quantity`; tie → any product with that max; empty repo → `""`).

**Catch-all** for `GET /{id}`:

```csharp
if (int.TryParse(id, out var orderId))
{
    var order = repository.GetById(orderId);
    return order is not null ? Results.Ok(order) : Results.NotFound();
}

var ordersByProduct = repository.GetAll()
    .Where(o => o.ProductId == id)
    .ToList();

return ordersByProduct.Count > 0 ? Results.Ok(ordersByProduct) : Results.NotFound();
```

### 3. Legacy routes (optional)

Mirror group handlers under `/orders/{orderId:int}`, `/orders/product/...`, `/orders/range/...` with `*Legacy` route names. Not required for grading — see [`api.http`](OrderProcessing/api.http).

## Code

- Follow [.editorconfig](.editorconfig) — do not change analyzer settings.
- *OrderProcessing* enables [.NET analyzers](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/overview) and [StyleCop.Analyzers](https://www.nuget.org/packages/StyleCop.Analyzers).
- Optional: [SonarLint for Visual Studio](https://marketplace.visualstudio.com/items?itemName=SonarSource.SonarLintforVisualStudio2022) before AutoCode Quality phase.

## Completion checklist

1. DI from assignment 1 complete — no `NotImplementedException` on the DI path in services and `Program.cs`.
2. `GetById` looks up by persisted `OrderResult.Id`.
3. Route group `/api/v1/orders` with tag **`Orders API v1`**.
4. All primary `.WithName(...)` / `.WithTags(...)` on group routes match the AutoCode contract.
5. Catch-all `GET /{id}` registered **after** specific routes.
6. **`dotnet test` → 79/79**; routing requests in [`api.http`](OrderProcessing/api.http) return **200** (not **404**).

## Validation

1. `dotnet build` — no errors.
2. `dotnet test` — initial stub **10/79** (provided code only; DI + routing TODOs). After **DI + `GetById` + routing**, **79/79**.
3. `dotnet run --project OrderProcessing` (`http://localhost:5000`, see [`launchSettings.json`](OrderProcessing/Properties/launchSettings.json)).

**HTTP requests file (`api.http`):** **Required local verification** — AutoCode uses `dotnet build`, `dotnet test`, and analyzers only. REST Client setup is in the **dependency-injection** task (README → **Validation**). Run [`OrderProcessing/api.http`](OrderProcessing/api.http) while the app is running — DI baseline plus routing endpoints from this assignment. Use `@orderId` (default `1`) after `createOrderV1`, or set it from the POST response `id`. Comments list **Expected** status codes and bodies. On the **initial clone stub** (DI and routing not implemented), most requests return **404**. After **DI** is complete, `/orders`, `/di-demo`, and `/factory-demo` work; **`/api/v1/orders/...`** still return **404** until routing is implemented. When complete, verify the **Completion checklist**.

On the stub, **`OrderServiceTests` fail until the `OrderService` constructor is implemented** (same as DI).

```bash
git clone <repository-url>
cd routing
dotnet restore
dotnet build
dotnet test
dotnet run --project OrderProcessing
```

## Testing

```bash
dotnet test --verbosity normal
```

Public suite: DI regression, route constraints, groups, search/recent filters, catch-all, `GetById`. Grading: `dotnet build` + **79/79** + analyzers. This assignment is **public-tests only** by design (no hidden suite in the etalon) — AutoCode grading uses the same **79** public tests.

## Notice

Training material for the ASP.NET Core course. Not intended for production use.
