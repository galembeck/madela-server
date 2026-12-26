# MDL_Backend

Backend for the backoffice of [Mádela](https://www.madelapet.com.br/), a store of raised feeders, furniture and accessories for dogs and cats.

## Status

Early stage. The API currently has login, health checks and a `User` entity.

Planned:

- Read-only sync of products, stock and sales from Mádela's Nuvemshop store
- Materials, and what each product uses
- Costs and margins
- Production tracking

Products, prices and stock are edited only in Nuvemshop.

## Tech stack

.NET 11, ASP.NET Core, EF Core, PostgreSQL and JWT authentication.

## Structure

| Folder | Contents |
|---|---|
| `Api` | Controllers, DTOs, validation, authentication and middleware |
| `Domain` | Entities, business services and repository interfaces |
| `Repository` | Database context, mappings, migrations and repositories |
| `IoC` | Dependency injection setup |
| `checks` | Smoke and PostgreSQL checks |
| `scripts` | Setup, migration and verification scripts |

## Run locally

You need the .NET 11 SDK, PowerShell 7.1 or later, and a PostgreSQL database. From this folder:

```powershell
./scripts/setup.ps1
./scripts/update-database.ps1
dotnet run --project Api
```

This uses the `Localhost` profile. Setup asks for the database connection string and generates a JWT key. Both are stored outside the repository.

API documentation (Scalar) is at http://localhost:5050/scalar. No user is created by default.

### With Docker

```powershell
./scripts/setup.ps1 -Docker
docker compose up -d --build
```

This starts PostgreSQL, applies the migrations and runs the API on the same address. Keep the generated `.env` file out of version control.

## Environments

`ASPNETCORE_ENVIRONMENT` selects the environment. Any other name stops the API at startup.

| Environment | Use | Secrets come from | Scalar |
|---|---|---|---|
| `Localhost` | Your machine | User Secrets | Yes |
| `Development` | Shared development and Docker Compose | User Secrets or environment variables | Yes |
| `Homolog` | Testing before release | Environment variables | No |
| `Production` | Live | Environment variables | No |

Shared settings are in `Api/appsettings.json`, and each environment overrides them in `Api/appsettings.<Environment>.json`. Never put secrets in these files. `Homolog` and `Production` need `ConnectionStrings__Default` and `Jwt__Key`, plus `Cors__AllowedOrigins__0` for the frontend address.

## Common tasks

```powershell
./scripts/create-migration.ps1 -Name MyChange   # create a migration
./scripts/update-database.ps1                   # apply migrations
./scripts/verify.ps1                            # build and run the checks
```
