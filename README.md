# PruebaIA2 - API REST

API REST en ASP.NET Core para gestión de clientes, productos, pedidos, facturas e informes, con autenticación JWT y EF Core (SQL Server).

## Stack técnico
- **Framework**: .NET 8 (`TargetFramework: net8.0`)
- **Web API**: ASP.NET Core
- **Autenticación**: `Microsoft.AspNetCore.Authentication.JwtBearer 8.0.x`
- **ORM**: `Microsoft.EntityFrameworkCore 9.0.x` + `SqlServer`
- **Herramientas EF**: `Microsoft.EntityFrameworkCore.Tools 9.0.x`
- **Documentación**: `Swashbuckle.AspNetCore` (Swagger/OpenAPI)

Fuente: `PruebaIA2/PruebaIA2.csproj` y controladores bajo `PruebaIA2/Controllers/`.

## Estructura relevante
- `PruebaIA2/Program.cs`: configuración de servicios/middleware (Swagger, Auth, DbContext, etc.).
- `PruebaIA2/appsettings.json`: cadena de conexión y clave JWT.
- `PruebaIA2/Data/AppDbContext.cs`: contexto EF Core y relaciones.
- `PruebaIA2/Controllers/`: controladores de dominio.
  - `AuthController.cs` (ruta base `auth`)
  - `CustomersController.cs` (ruta base `api/customers`)
  - `ProductsController.cs` (ruta base `api/products`)
  - `OrdersController.cs` (ruta base `orders`, protegido con `[Authorize]`)
  - `InvoicesController.cs` (ruta base `api/invoices`, protegido con `[Authorize]`)
  - `ReportsController.cs` (ruta base `api/reports`, protegido con `[Authorize]`)

## Requisitos
- .NET SDK 8.0
- SQL Server (local o remoto)

## Configuración
1. Edita `PruebaIA2/appsettings.json`:
   - `ConnectionStrings:DefaultConnection`: apunta a tu SQL Server y base de datos.
   - `Jwt:Key`: usa una clave de al menos 32 caracteres (no compartas en repos públicos).

   Ejemplo:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=MIHOST\\SQLSERVER;Database=PRUEBAIA2;Trusted_Connection=True;TrustServerCertificate=True;"
     },
     "Jwt": { "Key": "ClaveSuperSecretaDeAlMenos32Caracteres!!!!" }
   }
   ```

2. Variables de entorno (opcional, recomendado para producción):
   - `ConnectionStrings__DefaultConnection`
   - `Jwt__Key`

## Base de datos
El proyecto usa EF Core con `AppDbContext`. Si existen migraciones, aplica:

```bash
# dentro de la carpeta PruebaIA2/
_dotnet tool install --global dotnet-ef_   # si no lo tienes
 dotnet ef database update
```

Si no hay migraciones en el repo, crea una inicial y aplica:
```bash
 dotnet ef migrations add InitialCreate
 dotnet ef database update
```

> Nota: Las relaciones principales están configuradas en `OnModelCreating` (por ejemplo, `Order` → `OrderLine` con borrado en cascada).

## Ejecutar
Desde `PruebaIA2/` (donde está el `.csproj`):

```bash
 dotnet restore
 dotnet build
 dotnet run
```

Por defecto, Swagger estará disponible en:
- `https://localhost:7043/swagger` (o el puerto HTTPS asignado)
- `http://localhost:5043/swagger` (o el puerto HTTP asignado)

Revisa la salida de `dotnet run` para los puertos exactos.

## Autenticación
- Endpoint de login: `POST /auth/login`
- Cuerpo JSON:
  ```json
  {
    "email": "usuario@dominio.com",
    "password": "clave"
  }
  ```
- Respuesta exitosa: `{ "accessToken": "<JWT>", "expiresIn": 3600 }`
- Usa el token en el encabezado: `Authorization: Bearer <JWT>` para acceder a endpoints protegidos (`orders`, `api/invoices`, `api/reports` y `auth/logout`).

> Importante: En `AuthController.cs` actualmente la contraseña se compara en texto plano (campo `PasswordHash`). Se recomienda cambiar a hashing seguro (por ejemplo, BCrypt) para producción.

## Endpoints principales (resumen)
- **Auth** (`auth`)
  - `POST /auth/login`
  - `POST /auth/logout` (requiere JWT)

- **Customers** (`api/customers`)
  - `GET /api/customers`
  - `GET /api/customers/{id}`
  - `POST /api/customers`
  - `PUT /api/customers/{id}`
  - `DELETE /api/customers/{id}`

- **Products** (`api/products`)
  - `GET /api/products`
  - `GET /api/products/{id}`
  - `POST /api/products`
  - `PUT /api/products/{id}`
  - `DELETE /api/products/{id}`

- **Orders** (`orders`) [protegido]
  - `GET /orders?search=&status=&customerId=&page=&pageSize=`
  - `GET /orders/{id}`
  - `POST /orders` (crear pedido)
  - `PUT /orders/{id}` (actualizar pedido)
  - `POST /orders/{id}/confirm` (confirma y descuenta inventario)
  - `POST /orders/{id}/cancel` (anula y revierte inventario)

- **Invoices** (`api/invoices`) [protegido]
  - `POST /api/invoices` (genera factura desde pedido confirmado)
  - `GET /api/invoices` (listar/buscar con filtros y paginación)
  - `GET /api/invoices/{id}` (detalle con líneas y productos)
  - `POST /api/invoices/{id}/cancel` (anula factura y revierte inventario)

- **Reports** (`api/reports`) [protegido]
  - `GET /api/reports/sales?dateFrom=&dateTo=` (ventas por fecha y resumen)
  - `GET /api/reports/receivables?customerId=&asOf=` (cartera abierta)

## Modelos y consideraciones
- Entidades: `User`, `Customer`, `Product`, `Order`, `OrderLine`, `Invoice`, `InventoryMove`.
- Cálculos en pedidos/facturas consideran `Qty`, `UnitPrice`, `TaxRatePct`, `Subtotal`, `Tax`, `Total`.
- Serialización JSON: para evitar referencias circulares entre `Order` y `OrderLine`, se utilizó `[JsonIgnore]` en la propiedad de navegación correspondiente en `OrderLine` (ver `Models/OrderLine.cs`).

## Desarrollo y pruebas
- Archivo `PruebaIA2.http` contiene ejemplos para probar con el IDE.
- Usa Swagger para explorar y probar endpoints con JWT.

## Seguridad y buenas prácticas
- No publiques `appsettings.json` con claves reales.
- Usa hashing de contraseñas y roles/claims adecuados.
- Considera habilitar CORS según tus clientes front-end.

## Licencia
Define aquí tu licencia (MIT, propietario, etc.).
