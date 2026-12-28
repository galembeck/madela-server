# MDL_Backend

Backend for the backoffice of [Mádela](https://www.madelapet.com.br/), a store of raised feeders, furniture and accessories for dogs and cats.

## Status

Early stage. The API currently has authentication, users, products with stock, and orders.

Planned:

- Read-only sync of products, stock and sales from Mádela's Nuvemshop store
- Materials, and what each product uses
- Costs and margins
- Production tracking

Until that sync exists, products, stock and orders are entered by hand. After it, products, prices and stock will be edited only in Nuvemshop.

## Tech stack

.NET 11, ASP.NET Core, EF Core, PostgreSQL and JWT authentication.

## Structure

| Folder | Contents |
|---|---|
| `Api` | Controllers, DTOs, validation, authentication and middleware |
| `Domain` | Entities, enums (`Domain/Enumerator`, one file each, every value with an `[EnumDescription]`), business services and repository interfaces |
| `Repository` | Database context, mappings, migrations and repositories |
| `IoC` | Dependency injection setup |
| `checks` | Smoke, authentication, order and PostgreSQL checks |
| `scripts` | Setup, migration and verification scripts |

## Run locally

You need the .NET 11 SDK, PowerShell 7.1 or later, and a PostgreSQL database. From this folder:

```powershell
./scripts/setup.ps1
./scripts/update-database.ps1
dotnet run --project Api
```

This uses the `Localhost` profile. Setup asks for the database connection string and generates a JWT key. Both are stored outside the repository.

API documentation (Scalar) is at http://localhost:5050/scalar.

No user is created by default. Create the first administrator with:

```powershell
dotnet run --project Api -- create-admin
```

### With Docker

```powershell
./scripts/setup.ps1 -Docker
docker compose up -d --build
```

This starts PostgreSQL, applies the migrations and runs the API on the same address. Keep the generated `.env` file out of version control.

### Database only

To run the API from Visual Studio, start PostgreSQL and the test mailbox with `docker compose up -d postgres mailpit`. The database is at `localhost:5433`, with database and user `app` and the password from `.env`.

## Authentication

People sign in with e-mail and password. Only administrators create users.

| Endpoint | Purpose |
|---|---|
| `POST /auth/login` | Get an access token (10 minutes) and a refresh token (7 days) |
| `POST /auth/refresh` | Exchange the refresh token for a new pair. Each refresh token works once |
| `POST /auth/revoke` | Sign out |
| `POST /auth/password-recovery` | E-mail a 6-character code, valid for 10 minutes |
| `POST /auth/verify-recovery-code` | Check the code before asking for the new password. Only wrong codes count towards the limit of 5 attempts |
| `POST /auth/recover-password` | Set a new password with the code. Ends all open sessions |
| `GET /auth/me` | The signed-in user and their permissions |
| `/users` | List, create, change and deactivate users (administrators only) |

Locally, recovery e-mails go to the test mailbox at http://localhost:8025.

## Orders

| Endpoint | Purpose |
|---|---|
| `GET /orders` | All open orders, the most urgent first |
| `GET /orders/demands` | Products to produce: sold plus the minimum, minus the stock |
| `GET /orders/{id}` | One order, open or not |
| `POST /orders`, `PUT /orders/{id}` | Create or change an open order |
| `POST /orders/{id}/ship` | Close the order and take its pieces out of the stock. Refused without enough stock |
| `POST /orders/{id}/cancel` | Close the order without changing the stock |
| `/products` | List, create and change products and their stock |

An open order's situation is not saved. `OrderPlanner` works it out by sharing the stock among the open orders, starting with the ones that must ship first. `IN_PRODUCTION` and `batch` are reserved for production batches, which do not exist yet.

## Permissions

Roles are `ADMIN`, `FINANCE` and `PRODUCTION`. `Domain/Authorization/RolePermissions.cs` lists what each one can do.

- Restrict an endpoint or controller with `[RequirePermission(Permission.ORDERS_EDIT)]`. Use `[Authorize]` only when every signed-in user may call it, and `[AllowAnonymous]` for public endpoints.
- An endpoint with none of these is closed to everyone, administrators included.
- The role is read from the database on every request. It is not in the token, and the API ignores one sent by the browser.
- `/auth/me` sends the permissions so the frontend knows what to show. Changing them in the browser gives no access.
- A new permission is declared only here, in `Domain/Enumerator/Permission.cs`. The frontend has no copy: screens use the name that `/auth/me` sends.

## Environments

`ASPNETCORE_ENVIRONMENT` selects the environment. Any other name stops the API at startup.

| Environment | Use | Secrets come from | Scalar |
|---|---|---|---|
| `Localhost` | Your machine | User Secrets | Yes |
| `Development` | Shared development and Docker Compose | User Secrets or environment variables | Yes |
| `Homolog` | Testing before release | Environment variables | No |
| `Production` | Live | Environment variables | No |

Shared settings are in `Api/appsettings.json`, and each environment overrides them in `Api/appsettings.<Environment>.json`. Never put secrets in these files. `Homolog` and `Production` need `ConnectionStrings__Default` and `Jwt__Key`, plus `Cors__AllowedOrigins__0` for the frontend address, and `Email__Host`, `Email__From`, `Email__UserName` and `Email__Password` for the mail server.

## Common tasks

```powershell
./scripts/create-migration.ps1 -Name MyChange   # create a migration
./scripts/update-database.ps1                   # apply migrations
./scripts/verify.ps1                            # build and run the checks
```
