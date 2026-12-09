# EShopAPI

An ASP.NET Core REST API for a vinyl record shop, built as a full-stack portfolio project with [EShopClient](https://github.com/enjoythedivision/EShopClient).

The API handles the catalogue, guest and account orders, Identity authentication and admin operations. It calculates order totals from database prices and updates stock within a database transaction.

## Stack

C# / .NET 10, ASP.NET Core controllers, ASP.NET Core Identity, Entity Framework Core, Npgsql/PostgreSQL, OpenAPI and Scalar.

## Features

- Public product catalogue and category browsing.
- Identity registration and login, plus `/api/auth/me` for the current email and admin flag.
- Guest checkout and orders linked to authenticated users.
- Customers can read only their own orders; admins can read all orders, including guest orders.
- Admin-only product creation, editing, deletion and restocking, and order deletion.
- Server-side price calculation, DTO validation and stock checks.
- Order item snapshots retain title, artist and unit price even if a product changes or is deleted.

There is no payment integration in this version. Creating an order does not charge a card.

## Run locally

Requirements: .NET 10 SDK and a PostgreSQL database you can create tables in.

```sh
dotnet restore
```

Configure the connection using user secrets from the API directory:

```sh
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=eshop;Username=YOUR_USER;Password=YOUR_PASSWORD"
```

Use an Npgsql connection string (`Host=...;...`), not a `postgresql://` URL. For a hosted database, include the TLS options required by your provider. Keep real credentials out of tracked files.

Install the matching EF CLI if needed:

```sh
dotnet tool install --global dotnet-ef --version "10.*"
```

Apply migrations and start the API:

```sh
dotnet ef database update -- --environment Development
dotnet run --launch-profile http
```

- API: [http://localhost:5052/api/products](http://localhost:5052/api/products)
- Scalar: [http://localhost:5052/scalar/v1](http://localhost:5052/scalar/v1)
- OpenAPI: [http://localhost:5052/openapi/v1.json](http://localhost:5052/openapi/v1.json)

The HTTP profile is intended for local development. The optional HTTPS profile uses the ASP.NET Core development certificate. Scalar and OpenAPI are exposed only in Development. The local frontend origin is `http://localhost:5173`.

For deployment, set `ConnectionStrings__DefaultConnection` as an environment variable, apply migrations to the target database and configure CORS for the frontend origin.

## Accounts and admin access

Register and log in using the built-in Identity endpoints:

```http
POST /api/auth/register
Content-Type: application/json

{"email":"you@example.com","password":"YourChosenPassword1!"}
```

```http
POST /api/auth/login?useCookies=false
Content-Type: application/json

{"email":"you@example.com","password":"YourChosenPassword1!"}
```

Registration creates an account; login returns an `accessToken`. Send it on authenticated requests:

```http
Authorization: Bearer <accessToken>
```

The token is an ASP.NET Core Identity bearer token, not a JWT. `GET /api/auth/me` returns `email` and `isAdmin`. Normal accounts do not need a Customer role to place or view their orders.

Startup creates the `Admin` role if missing. It does not create an admin user or seed products on a new database. To give an account you own admin access on your development database, register it, start the API once to create the role, then run the following in your database tool, replacing the email:

```sql
INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
SELECT u."Id", r."Id"
FROM "AspNetUsers" AS u
CROSS JOIN "AspNetRoles" AS r
WHERE u."Email" = 'you@example.com' AND r."Name" = 'Admin'
ON CONFLICT DO NOTHING;
```

Log in again after assigning the role so the new token contains it. This SQL is a local setup step, not a public role-management endpoint.

### Shared demo account

The shared demo database has intentionally public portfolio credentials:

| Email | Password |
| --- | --- |
| `admin@eshop.demo` | `DemoAdmin2026!` |

This account is not created by migrations on a new database. Use it only with disposable demo data; it can edit and delete catalogue entries and orders. Never put real customer information in the shared demo.

## Application endpoints

| Method | Route | Access | Behavior |
| --- | --- | --- | --- |
| GET | `/api/products` | Public | List products |
| GET | `/api/products/{id}` | Public | Product details |
| GET | `/api/products/category/{category}` | Public | Filter by category |
| POST | `/api/products` | Admin | Create product with initial stock |
| PUT | `/api/products/{id}` | Admin | Replace editable details; preserve stock |
| DELETE | `/api/products/{id}` | Admin | Delete product; preserve order snapshots |
| POST | `/api/products/{id}/restock?quantity=3` | Admin | Add a positive stock quantity |
| GET | `/api/orders` | Signed in | Own orders, or all orders for Admin |
| GET | `/api/orders/{id}` | Signed in | Own order, or any order for Admin |
| POST | `/api/orders` | Public | Create guest or authenticated order |
| DELETE | `/api/orders/{id}` | Admin | Permanently delete order; no stock restoration |
| GET | `/api/auth/me` | Signed in | Current email and admin flag |

Identity also maps its built-in registration, login, refresh and account-management endpoints. See the generated OpenAPI document for their request shapes.

Categories are `Rock`, `Metal`, `Jazz`, `HipHop` and `Electronic`.

### Product request

```json
{
  "title": "Kind of Blue",
  "artist": "Miles Davis",
  "description": "A jazz album released in 1959.",
  "price": 24.90,
  "stock": 10,
  "imageUrl": "https://example.com/kind-of-blue.jpg",
  "productCategory": "Jazz"
}
```

`stock` is accepted on creation only. Omit it from `PUT` requests and use the restock endpoint to increase existing stock. The image URL must pass URL validation; an empty string is rejected.

### Order request

```json
{
  "customerName": "Alex Smith",
  "email": "alex@example.com",
  "shippingAddress": "12 Example Street, Athens",
  "items": [{ "productId": 1, "quantity": 2 }]
}
```

Use existing product IDs. Do not send prices, totals or a user ID. The API reads prices from the database and derives ownership from the authenticated identity. Requests without a token create guest orders. Guest orders are not automatically attached to accounts with the same email.

Responses contain the order ID, customer details, date, total and item snapshots with `productTitle`, `productArtist`, `quantity` and `unitPrice`.

## Stock and transactions

`OrderService` starts a transaction and decreases each product's stock with a conditional database update: the update succeeds only if enough stock remains. If a later item is unavailable, the transaction is disposed without committing, rolling back earlier decreases. Saving the order and reducing stock commit together.

This prevents overselling the same stock through concurrent order requests. Multi-product orders are currently processed in request order; overlapping requests with different item orders can deadlock. A consistent product ordering and handling transient database failures remain improvements.

## Responses

- `200`: reads and product updates; empty lists are `[]`.
- `201`: product or order created, with response data and a `Location` header.
- `204`: successful deletion or restocking.
- `400`: DTO/Identity validation errors or insufficient stock.
- `401`: authentication required or invalid login.
- `403`: authenticated user lacks the required role.
- `404`: missing resource or an order not visible to the caller.

Validation errors use a JSON `errors` object. Explicit business errors such as insufficient stock use text. Unexpected exceptions have no custom application-wide response format.

## Structure

```text
Controllers/   HTTP routes and authorization
Services/      Order creation, stock updates and order queries
DTOs/          Request validation and response contracts
Models/        Database entities and order snapshots
Mappers/       Entity-to-response mapping
Data/          Identity-aware EF Core DbContext
Migrations/    Database schema history
```

## Verification

```sh
dotnet build
dotnet list package --vulnerable --include-transitive
```

There is no committed automated test suite or smoke-test script in this repository. Historical local checks are not a substitute for reproducible repository tests.

## Known limitations

- No payments, delivery tracking, cancellation or refunds. Order deletion is administrative removal, not cancellation.
- An expired/invalid bearer token on anonymous checkout can currently fall back to guest checkout. A supplied but rejected token should instead be explicitly rejected before creating the order.
- Stock replenishment validates positive quantities but does not yet guard against integer overflow when adding very large values.
- No request idempotency protection: repeating an order request can create another order.
- No pagination for catalogue/order lists, automatic demo-data reset or public admin-role management.
- Startup needs database access to check/create the Admin role; migrations must already be applied.
- Public demo accounts are for disposable data only. This is a portfolio application, not a production shop.
