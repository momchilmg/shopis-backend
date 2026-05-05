# shop-be

ASP.NET Core Web API backend for a small shop assignment.

The API is intentionally focused and minimal: ASP.NET Core controllers, EF Core, SQL Server LocalDB, JSON HTTP endpoints, and README-based manual validation.

## Local Setup

### Prerequisites

- .NET 8 SDK
- Entity Framework Core CLI
- SQL Server LocalDB

Install EF Core CLI if it is not already installed:

```powershell
dotnet tool install --global dotnet-ef
```

Run the commands below from the directory containing `shop-be.csproj`.

### Database Configuration

Default connection string is configured in `appsettings.json` and `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=ShopIS;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  }
}
```

### Apply Migrations

```powershell
dotnet ef database update
```

### Build and Run

```powershell
dotnet build shop-be.csproj
dotnet run
```

Use the printed Kestrel URL for requests. Examples below assume:

```txt
http://localhost:5000
```

Replace it with your actual running URL if different.

## Response Shapes

Business validation, missing-resource, and conflict errors use:

```json
{
  "message": "..."
}
```

Paginated responses use:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 10,
  "totalCount": 0,
  "totalPages": 0
}
```

Malformed JSON or ASP.NET Core model-binding errors may be handled by ASP.NET Core before service-level validation.

## Routes

| Method | Route | Purpose |
| --- | --- | --- |
| `POST` | `/api/categories` | Create category |
| `GET` | `/api/categories` | List categories |
| `GET` | `/api/categories/{id}` | Get category |
| `PUT` | `/api/categories/{id}` | Update category |
| `DELETE` | `/api/categories/{id}` | Delete empty category |
| `POST` | `/api/products` | Create product |
| `GET` | `/api/products/{id}` | Get active product |
| `PUT` | `/api/products/{id}` | Update active product |
| `GET` | `/api/products?page=1&pageSize=10` | Browse active products |
| `GET` | `/api/categories/{categoryId}/products?page=1&pageSize=10` | Browse active products by category |
| `DELETE` | `/api/products/{id}` | Soft-delete product |
| `POST` | `/api/orders` | Create order |
| `POST` | `/api/orders/lookup` | Lookup order by order number and customer email |

## Categories

### Create Category

```powershell
curl -X POST http://localhost:5000/api/categories `
  -H "Content-Type: application/json" `
  -d "{\"name\":\"Coffee\"}"
```

Expected result:

```txt
201 Created
```

Example response:

```json
{
  "id": 1,
  "name": "Coffee"
}
```

### List Categories

```powershell
curl http://localhost:5000/api/categories
```

### Get Category

```powershell
curl http://localhost:5000/api/categories/1
```

### Update Category

```powershell
curl -X PUT http://localhost:5000/api/categories/1 `
  -H "Content-Type: application/json" `
  -d "{\"name\":\"Specialty Coffee\"}"
```

### Delete Empty Category

```powershell
curl -X DELETE http://localhost:5000/api/categories/1
```

### Category Rules

- `name` is required.
- `name` must not be blank.
- `name` must be 100 characters or fewer.
- Category route ids must be greater than 0.
- Missing category returns `404 Not Found`.
- Deleting a category with any associated product records returns `409 Conflict`.
- Soft-deleted products still count as associated product records.
- Categories are physically deleted only when no products reference them.
- Category soft delete is not part of the MVP.

## Products

### Create Product

```powershell
curl -X POST http://localhost:5000/api/products `
  -H "Content-Type: application/json" `
  -d "{\"name\":\"Espresso Beans\",\"description\":\"Whole bean coffee\",\"price\":12.50,\"stockQuantity\":10,\"categoryId\":1}"
```

Expected result:

```txt
201 Created
```

Example response:

```json
{
  "id": 1,
  "name": "Espresso Beans",
  "description": "Whole bean coffee",
  "price": 12.50,
  "stockQuantity": 10,
  "categoryId": 1
}
```

### Get Active Product

```powershell
curl http://localhost:5000/api/products/1
```

### Update Product

```powershell
curl -X PUT http://localhost:5000/api/products/1 `
  -H "Content-Type: application/json" `
  -d "{\"name\":\"Espresso Beans 250g\",\"description\":\"Updated description\",\"price\":13.25,\"stockQuantity\":8,\"categoryId\":1}"
```

### Product Rules

- `name` is required.
- `name` must not be blank.
- `name` must be 150 characters or fewer.
- `description` is required.
- `description` must not be blank.
- `description` must be 1000 characters or fewer.
- `price` must be at least `0.01`.
- `price` must have no more than 2 decimal places.
- `price` must fit the configured `decimal(18,2)` database precision.
- `stockQuantity` must be greater than or equal to 0.
- `categoryId` is required and must be greater than 0.
- Missing category returns `404 Not Found`.
- Missing product returns `404 Not Found`.
- Soft-deleted products return `404 Not Found` from normal product detail endpoints.

## Product Browsing

### List Active Products

```powershell
curl "http://localhost:5000/api/products?page=1&pageSize=10"
```

Example response:

```json
{
  "items": [
    {
      "id": 1,
      "name": "Espresso Beans",
      "description": "Whole bean coffee",
      "price": 12.50,
      "stockQuantity": 10,
      "categoryId": 1
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1
}
```

### Browse Active Products by Category

```powershell
curl "http://localhost:5000/api/categories/1/products?page=1&pageSize=10"
```

### Pagination Rules

- `page` defaults to `1`.
- `page` must be greater than or equal to 1.
- `pageSize` defaults to `10`.
- `pageSize` must be between 1 and 100.
- Invalid pagination returns `400 Bad Request`.
- Product listing returns only active, non-soft-deleted products.
- Category browsing returns only active, non-soft-deleted products in the selected category.
- Category browsing validates `categoryId`.
- Missing category returns `404 Not Found`.

### Soft-delete Product

```powershell
curl -X DELETE http://localhost:5000/api/products/1
```

### Soft-delete Rules

- Product delete marks `IsDeleted` and `DeletedAtUtc`.
- Product rows are not physically deleted through the normal product API.
- Soft-deleted products are hidden from product detail, product listing, category browsing, and checkout.
- Soft-deleted products remain relevant for guarded category deletion and historical order traceability.

## Orders

### Create Order

```powershell
curl -X POST http://localhost:5000/api/orders `
  -H "Content-Type: application/json" `
  -d "{\"customerName\":\"Ada Lovelace\",\"customerEmail\":\"ada@example.com\",\"customerPhone\":\"+359888123456\",\"shippingAddress\":\"1 Computation Way\",\"items\":[{\"productId\":1,\"quantity\":2}]}"
```

Expected result:

```txt
201 Created
```

Example response:

```json
{
  "id": 1,
  "orderNumber": "ORD-20260501-00000001",
  "customerName": "Ada Lovelace",
  "customerEmail": "ada@example.com",
  "customerPhone": "+359888123456",
  "shippingAddress": "1 Computation Way",
  "createdAtUtc": "2026-05-01T12:00:00Z",
  "totalAmount": 25.00,
  "items": [
    {
      "id": 1,
      "productId": 1,
      "productNameSnapshot": "Espresso Beans",
      "unitPriceSnapshot": 12.50,
      "quantity": 2,
      "lineTotalSnapshot": 25.00
    }
  ]
}
```

### Lookup Order

Orders are not retrieved by sequential database id in the public API. Use order number plus customer email.

```powershell
curl -X POST http://localhost:5000/api/orders/lookup `
  -H "Content-Type: application/json" `
  -d "{\"orderNumber\":\"ORD-20260501-00000001\",\"customerEmail\":\"ada@example.com\"}"
```

### Order Creation Rules

- `customerName` is required.
- `customerName` must not be blank.
- `customerName` must be 150 characters or fewer.
- `customerEmail` is required.
- `customerEmail` must not be blank.
- `customerEmail` must have a basic valid email format.
- `customerEmail` must be 254 characters or fewer.
- `customerPhone` is required.
- `customerPhone` must not be blank.
- `customerPhone` must be 30 characters or fewer.
- `shippingAddress` is required.
- `shippingAddress` must not be blank.
- `shippingAddress` must be 500 characters or fewer.
- `items` is required and must contain at least one item.
- Each item requires `productId > 0`.
- Each item requires `quantity > 0`.
- `items` cannot contain null order items.
- Duplicate `productId` values in one checkout request return `400 Bad Request`.
- Missing products return `404 Not Found`.
- Soft-deleted products return `404 Not Found`.
- Quantity above available stock returns `400 Bad Request`.
- Client-submitted totals are not accepted or trusted.
- The server generates `orderNumber`.
- Final order number format is `ORD-{yyyyMMdd}-{orderId:D8}`.
- `customerEmail` is normalized before storage for later lookup.
- Product stock is decremented only after all validation passes.
- Order creation persists order, order items, snapshots, total amount, and stock decrement in one transaction.
- Failed validation creates no partial order, no partial order items, and no stock decrement.

### Order Lookup Rules

- Lookup uses `orderNumber` plus `customerEmail`.
- `orderNumber` is required.
- `orderNumber` must not be blank.
- `orderNumber` must be 40 characters or fewer.
- Lookup is tolerant of lowercase order number input.
- `customerEmail` is required.
- `customerEmail` must not be blank.
- `customerEmail` must have a basic valid email format.
- `customerEmail` must be 254 characters or fewer.
- Phone and shipping address are required for order creation but are not required for lookup.
- Missing or nonmatching order lookup returns `404 Not Found`.

### Historical Order Rules

- Order responses use persisted `Order` and `OrderItem` snapshot fields.
- Historical responses do not use current product navigation data.
- Product rename does not change historical order responses.
- Product price change does not change historical order responses.
- Product description change does not change historical order responses.
- Product stock quantity change does not change historical order responses.
- Product soft delete does not change historical order responses.
- Item snapshots include:
  - `productNameSnapshot`
  - `unitPriceSnapshot`
  - `quantity`
  - `lineTotalSnapshot`

## Validation Summary

- Invalid business input, route ids, and query parameters return `400 Bad Request`.
- Missing categories, products, or orders return `404 Not Found`.
- Guarded category delete conflicts return `409 Conflict`.
- Route ids must be greater than 0.
- Product pagination query parameters are validated.
- Request-driven persistence uses EF Core LINQ and parameterized queries.
- Raw SQL is not used for MVP request handlers.
- Malformed JSON or model-binding errors may be handled by ASP.NET Core before service-level validation.

## Manual Flow

A user can validate the core behavior manually with these steps:

1. Create a category.
2. Create one or more products with `description` and `stockQuantity`.
3. Browse products using pagination.
4. Browse products by category using pagination.
5. Create an order with customer contact data and submitted items.
6. Confirm stock is decremented after successful checkout.
7. Lookup the order using `orderNumber` plus `customerEmail`.
8. Update a product name, description, price, or stock quantity.
9. Lookup the same order again and confirm historical snapshot values did not change.
10. Soft-delete a product.
11. Confirm the product no longer appears in active browsing.
12. Lookup the same order again and confirm it remains readable.
13. Attempt to delete a category that still has product records and confirm `409 Conflict`.
