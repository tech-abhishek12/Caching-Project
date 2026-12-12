# Store Data Service

A reusable ADO.NET data access library with caching, exposed through an ASP.NET Core Web API.
The example domain is a small shop: categories, products and orders.

## Run it

Requires the .NET 10 SDK and SQL Server LocalDB. To use another SQL Server, change the
`StoreDb` connection string in `src/Store.Api/appsettings.json`.

```powershell
dotnet run --project src/Store.Api
```

The API listens on http://localhost:5080. In the Development environment, it creates the database,
tables and sample data on first start (`src/Store.Data/Database/schema.sql`).

```powershell
dotnet test
```

The tests use a separate LocalDB database, `StoreDbTests`.

## Endpoints

| Method | Route | Purpose | Cached |
|---|---|---|---|
| GET | `/api/products` | List products | Yes |
| GET | `/api/products/{id}` | Get one product | Yes |
| POST | `/api/products` | Create a product | Clears cache |
| PUT | `/api/products/{id}` | Replace a product | Clears cache |
| DELETE | `/api/products/{id}` | Delete a product | Clears cache |
| GET | `/api/catalog` | Categories with their products | Yes |
| POST | `/api/orders` | Place an order | Clears cache |
| GET | `/api/orders/{id}` | Get one order | No |

Errors are returned as JSON problem details: 400 for invalid input, 404 for a missing record,
and 409 for a conflict such as too little stock.

### Try it

With the API running, open a second PowerShell window:

```powershell
# Run twice: the API console shows "Cache MISS catalog", then "Cache HIT catalog".
Invoke-RestMethod http://localhost:5080/api/catalog

# Place an order, then see that the stock has gone down.
$order = '{"customerName":"Asha","items":[{"productId":1,"quantity":2}]}'
Invoke-RestMethod http://localhost:5080/api/orders -Method Post -ContentType application/json -Body $order
Invoke-RestMethod http://localhost:5080/api/products/1

# Product 4 does not have enough stock, so this fails with 409 and product 1 keeps its stock.
$order = '{"customerName":"Asha","items":[{"productId":1,"quantity":2},{"productId":4,"quantity":900}]}'
Invoke-RestMethod http://localhost:5080/api/orders -Method Post -ContentType application/json -Body $order
Invoke-RestMethod http://localhost:5080/api/products/1
```

## Where each requirement is met

| Requirement | Location |
|---|---|
| CRUD with `SqlConnection`, `SqlCommand` and parameters | `Repositories/ProductRepository.cs` |
| Disconnected read with `SqlDataAdapter` and `DataSet` | `ProductRepository.GetCatalog` |
| Transaction across several tables | `OrderRepository.PlaceAsync` |
| REST endpoints returning JSON | `src/Store.Api/Controllers` |
| Cache with configurable expiration | `Caching/ProductCache.cs`, `Cache:ExpirationSeconds` in `appsettings.json` |

## Design decisions

- **Connected or disconnected.** CRUD uses a data reader, which is fast and asynchronous. The catalog
  uses a `DataSet`, because it loads two tables and joins them in memory with a `DataRelation`.
  `SqlDataAdapter.Fill` has no asynchronous version, but caching means it rarely runs.
- **Transactions.** Placing an order updates `Products` and inserts into `Orders` and `OrderItems`.
  If any step fails, everything is rolled back.
- **No overselling.** Stock is checked and reduced in one `UPDATE ... WHERE Stock >= @Quantity`, so
  two simultaneous orders cannot both take the last item.
- **Caching is a separate layer.** `CachedProductRepository` wraps `ProductRepository`, so the SQL code
  knows nothing about the cache. Every write clears the cached product data, and the expiration time
  covers changes made outside the API.

## Limitations

- The cache is in memory, so each server has its own copy. Several servers would need a shared cache such as Redis.
- `PUT` replaces the whole product, including stock, so it can overwrite a stock change made by an order
  at the same moment. A `ROWVERSION` column would detect this.
- There is no authentication or paging.
