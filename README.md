# ADODataService

An ASP.NET Core Web API demonstrating ADO.NET connected and disconnected data access, parameterized SQL commands, in-memory caching, and transactional order processing.

## Technologies
- C# / ASP.NET Core Web API (.NET 8)
- ADO.NET with `Microsoft.Data.SqlClient`
- SQL Server
- `SqlDataReader` for connected reads
- `SqlDataAdapter` and `DataSet` for disconnected reads
- `IMemoryCache` for in-memory caching
- Swagger / OpenAPI for API testing

## Project structure
```text
ADODataService/
├── Controllers/       # Products and Orders API endpoints
├── Database/          # SQL database creation script
├── Models/            # Product and order request models
├── Repositories/      # ADO.NET repository and interface
├── appsettings.json   # Connection string and cache settings
├── Program.cs         # Dependency injection and middleware
└── ADODataService.csproj
```

## Requirements
- Visual Studio 2026 with the ASP.NET and web development workload
- .NET 8 SDK
- SQL Server Express or Developer
- SQL Server Management Studio (SSMS)

## Database setup
1. Start your SQL Server instance.
2. Open `Database/ADODataDB.sql` in SSMS.
3. Connect to your SQL Server instance and execute the complete script.
4. Confirm that `ADODataDB` and the `Products`, `Orders`, and `OrderItems` tables exist.

The script checks whether the database and tables exist and inserts sample products only when the Products table is empty. It does not delete existing data.

## Configure the connection string
In `appsettings.json`, replace `YOUR_SERVER_NAME` with your actual SQL Server instance name. For SQL Server Express, a common example is:
```json
"DefaultConnection": "Server=.\\SQLEXPRESS;Database=ADODataDB;Trusted_Connection=True;TrustServerCertificate=True;"
```
A default local instance may use `Server=localhost`. Use the instance name that matches your installation. Never commit real passwords or credentials to GitHub.

## Run in Visual Studio 2026
1. Extract the ZIP and open `ADODataService.csproj` in Visual Studio.
2. Confirm the .NET 8 SDK and ASP.NET/web workload are installed.
3. Configure the SQL Server connection string.
4. Allow NuGet package restore.
5. Select **Build > Build Solution**.
6. Press **F5** or **Ctrl+F5**.
7. Open the HTTPS address shown by the application and append `/swagger`.

Alternatively, open a terminal in the project folder and run:
```powershell
dotnet restore
dotnet build
dotnet run
```

## API endpoints
| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/products` | Get all products (cached) |
| GET | `/api/products/{id}` | Get one product (cached) |
| GET | `/api/products/disconnected` | Get products using `SqlDataAdapter` and `DataSet` |
| POST | `/api/products` | Add a product |
| PUT | `/api/products/{id}` | Update a product |
| DELETE | `/api/products/{id}` | Delete a product |
| POST | `/api/orders` | Create an order and reduce stock transactionally |

### Create product example
```json
{ "productName": "Headphones", "price": 2000, "quantity": 15 }
```
### Update product example
```json
{ "productId": 1, "productName": "Gaming Laptop", "price": 65000, "quantity": 12 }
```
### Create order example
```json
{
  "customerName": "Rahul",
  "items": [
    { "productId": 1, "quantity": 2 },
    { "productId": 2, "quantity": 1 }
  ]
}
```

## Caching
`CacheSettings:ExpirationMinutes` controls the cache duration (default 5 minutes). Product cache entries are invalidated after product changes and successful order creation. `IMemoryCache` is local to the running application instance.

## GitHub
Do not commit passwords, private connection strings, `bin/`, `obj/`, or `.vs/` folders. Keep the database script in the repository so others can create the database.
