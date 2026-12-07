### EshopAPI

A REST API for a music shop, built with ASP.NET Core and PostgreSQL. It manages a product catalogue and customer orders, including stock checks and order totals.

This is a portfolio project. It covers the backend of the shop, from saving products to placing an order and returning useful error messages to the frontend.

#### What it does

Products have a title, artist, description, price, stock quantity, image URL and category.

Customers can place an order with their name, email, shipping address and a list of products. The API checks that each product exists and that enough stock is available. It uses prices from the database to calculate the total, then saves the order and reduces the stock. Each order item keeps the price from the time of purchase.

#### Built with

- C# and .NET 10
- ASP.NET Core controllers
- Entity Framework Core
- PostgreSQL
- OpenAPI and Scalar for exploring the endpoints

#### Running it locally

From the project directory, restore the packages:

```bash
dotnet restore
```

Store your database URL in user secrets:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=HOST;Port=5432;Database=DATABASE;Username=USER;Password=PASSWORD;SSL Mode=Require"
```

Replace the placeholders with your own connection details. The application expects an Npgsql connection string starting with `Host=`. Use the actual username and password without URL encoding. Values containing semicolons must be quoted according to Npgsql connection string rules.

For deployment, use an environment variable named `ConnectionStrings__DefaultConnection` with the same connection string format. Replace any existing `postgresql://` URL with the Npgsql format before deploying this version. Keep real credentials out of the repository.

Install the EF Core command-line tool if you do not already have a compatible version:

```bash
dotnet tool install --global dotnet-ef --version "10.*"
```

Apply the migrations and start the API:

```bash
dotnet ef database update -- --environment Development
dotnet run --launch-profile http
```

The API runs at `http://localhost:5052`. Open `http://localhost:5052/scalar/v1` to try the endpoints. Scalar and the OpenAPI document are available in the Development environment.

#### Demo admin account

The shared demo database contains an admin account for portfolio reviews and interviews:

| Field | Value |
| --- | --- |
| Email | `admin@eshop.demo` |
| Password | `DemoAdmin2026!` |
| Role | `Admin` |

Log in with `POST /api/auth/login?useCookies=false`:

```json
{
  "email": "admin@eshop.demo",
  "password": "DemoAdmin2026!"
}
```

Send the returned `accessToken` as `Authorization: Bearer <accessToken>` when creating, updating or deleting products. The account is stored in the shared demo database; applying migrations to a separate empty database does not create it automatically. These are intentionally public demo credentials for demo data only.

#### Endpoints

| Method | Route | What it does |
| --- | --- | --- |
| GET | `/api/products` | Lists all products |
| GET | `/api/products/{id}` | Returns one product |
| GET | `/api/products/category/{category}` | Lists products in a category |
| POST | `/api/products` | Creates a product |
| PUT | `/api/products/{id}` | Updates a product |
| DELETE | `/api/products/{id}` | Deletes a product |
| GET | `/api/orders` | Lists orders with their items |
| GET | `/api/orders/{id}` | Returns one order with its items |
| POST | `/api/orders` | Creates an order and reduces stock |
| DELETE | `/api/orders/{id}` | Deletes an order |

`PUT` expects the full set of editable product fields.

For example, a product request looks like this:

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

An order request looks like this. Use an existing product ID:

```json
{
  "customerName": "Alex Smith",
  "email": "alex@example.com",
  "shippingAddress": "12 Example Street, Athens",
  "items": [
    {
      "productId": 1,
      "quantity": 2
    }
  ]
}
```

The client does not need to send prices or a total. The API calculates them.

#### Responses and errors

Successful reads and product updates return `200`. Creating a product or an order returns `201` with the saved data and a `Location` header. Successful deletions return `204` with no body. A list with no results returns `200` and `[]`.

A missing product or order returns `404` with a short message such as `Product not found.`. An order without enough stock returns `400` with a message explaining which product is unavailable.

DTO validation also returns `400`, with a JSON body containing an `errors` object. These checks cover required fields, email and image URL formats, product field lengths, price limits, non-negative stock and positive order quantities. An order must contain at least one item.

Unexpected exceptions propagate to ASP.NET Core without a custom exception handler. Responses to these failures do not have a guaranteed application-defined body. In the frontend, handle unexpected `500` responses with a generic error message; read the plain text body for explicit controller errors and the JSON body for validation errors.

#### Checking the API

The repository includes a Python script that sends real HTTP requests. It uses only the Python 3 standard library.

The latest local run passed 86 checks against PostgreSQL, including the error responses when the database was unavailable. The [test results](docs/api-test-results.md) describe what was checked and the validation fix found during the run.

Use a separate, empty PostgreSQL database for these tests. In a separate terminal, set its URL, apply the migrations and start the API:

```bash
export ConnectionStrings__DefaultConnection='Host=HOST;Port=5432;Database=eshop_api_test;Username=USER;Password=PASSWORD;SSL Mode=Require'
dotnet ef database update -- --environment Development
dotnet run --launch-profile http
```

Then run the checks from another terminal:

```bash
python3 scripts/smoke_test.py --base-url http://localhost:5052
```

The script checks product and order endpoints, validation errors, missing records, order totals, saved prices and stock changes. It also checks that rejected orders leave stock unchanged. It refuses to create data if either collection is already populated and removes its own records when it finishes.

To check the error responses when the database is unavailable, start another API instance with an unreachable local database address:

```bash
ConnectionStrings__DefaultConnection='Host=127.0.0.1;Port=1;Database=eshop_api_test;Username=test;Password=test;SSL Mode=Require' \
  dotnet run --no-launch-profile -- --urls http://localhost:5053
```

Run the error checks against that instance:

```bash
python3 scripts/smoke_test.py --base-url http://localhost:5053 --database-unavailable
```

#### Current limits / future improvements

ASP.NET Core Identity provides registration and login. Creating, updating and deleting products requires the `Admin` role. Order endpoints do not yet enforce authentication or per-user ownership, and registration does not yet assign the `Customer` role. This version uses demo data only.

Stock checks do not yet protect against simultaneous orders buying the same last item. Product deletion also needs attention: the current migrations use cascade delete for order items linked to a product, which can affect order history. Deleting an order does not restore stock.

Payments, delivery tracking and a customer account system are outside the current scope.
