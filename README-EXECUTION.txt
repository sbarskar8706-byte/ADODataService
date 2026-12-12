ADODataService - Visual Studio execution guide
==============================================

REQUIREMENTS
- Visual Studio 2022
- .NET 8 SDK
- SQL Server (Express/Developer) and SSMS

1. Extract ADODataService.zip.
2. Open ADODataService.csproj in Visual Studio.
3. In SSMS, open Database/ADODataDB.sql and execute the whole script.
4. In appsettings.json, replace YOUR_SERVER_NAME with your SQL Server instance.
   Examples: localhost  OR  .\SQLEXPRESS  OR  COMPUTERNAME\SQLEXPRESS
   For Windows authentication, keep Trusted_Connection=True.
5. In Visual Studio, allow NuGet restore.
6. Build > Build Solution.
7. Run with F5 or Ctrl+F5.
8. Open the Swagger URL shown by the browser, usually /swagger.

API TESTS
GET     /api/products
GET     /api/products/1
GET     /api/products/disconnected
POST    /api/products
PUT     /api/products/1
DELETE  /api/products/5
POST    /api/orders

POST /api/products JSON:
{
  "productName": "Headphones",
  "price": 2000,
  "quantity": 15
}

PUT /api/products/1 JSON:
{
  "productId": 1,
  "productName": "Gaming Laptop",
  "price": 65000,
  "quantity": 12
}

POST /api/orders JSON:
{
  "customerName": "Rahul",
  "items": [
    { "productId": 1, "quantity": 2 },
    { "productId": 2, "quantity": 1 }
  ]
}

CACHE
Cache expiration is configured in appsettings.json:
"ExpirationMinutes": 5
The API clears relevant product cache entries after product changes and successful order creation.

NOTES
- If SQL Server uses SQL authentication, change the connection string to:
  Server=YOUR_SERVER_NAME;Database=ADODataDB;User Id=YOUR_USERNAME;Password=YOUR_PASSWORD;TrustServerCertificate=True;
- Do not share real database passwords.
- The API's memory cache is local to this running application instance.
