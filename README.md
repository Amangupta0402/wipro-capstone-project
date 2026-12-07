# XYZ Events - Event Management System

Wipro COE .NET Full Stack capstone. C# / .NET 10, ASP.NET Core Web API, Blazor WebAssembly, EF Core + SQL Server, ASP.NET Identity + JWT, GitHub Actions CI/CD, deployable to Azure App Service. See `docs/Technology_Stack_and_Architecture.pdf`.

## Features
- **Participant**: register/login/reset password, search & filter events, book, waitlist (auto-promotion), cancel, booking history, notifications.
- **Organiser**: create/edit/publish/cancel/delete events, categories, attendance marking, attendance report + CSV, dashboard.
- **Admin**: everything above for all events, user & role management, categories, platform dashboard.
- Reminders (24h before) and automatic "Completed" status via a background worker.

## Run locally
Prereqs: .NET 10 SDK, SQL Server (LocalDB on Windows via Visual Studio, SQL Server Express/Developer, or an Azure SQL database).

```bash
dotnet run --project src/EventManagement.Api        # https://localhost:7001
```
The default Development connection string uses SQL Server LocalDB (`(localdb)\MSSQLLocalDB`). On macOS/Linux or without LocalDB, set another SQL Server connection string:
```bash
dotnet user-secrets init --project src/EventManagement.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=EventManagementDb;User Id=sa;Password=<pwd>;TrustServerCertificate=True" --project src/EventManagement.Api
```
Demo accounts (Development only): `admin@xyzevents.com / Admin@12345`, `organiser@xyzevents.com / Organiser@123`, `participant@xyzevents.com / Participant@123`.
API docs (Development): `/openapi/v1.json`. Health: `/health`.

## Database migrations
Without migrations the app falls back to `EnsureCreated` (fine for demos). For real deployments:
```bash
dotnet tool install --global dotnet-ef
./scripts/add-migration.sh InitialCreate     # commit the generated Persistence/Migrations folder
```
Migrations are applied automatically at startup.

## Tests
```bash
dotnet test
```

## Deploy to Azure
See `docs/AZURE_DEPLOYMENT.md` (Bicep + GitHub Actions, or `scripts/deploy-azure.sh`).

## Configuration
| Key | Purpose |
|---|---|
| `ConnectionStrings__DefaultConnection` | SQL Server / Azure SQL |
| `Jwt__Key` | JWT signing key (>= 32 chars) - required, validated at startup |
| `Seed__AdminEmail`, `Seed__AdminPassword` | creates the first Admin |
| `KeyVault__Uri` | load secrets from Key Vault (Managed Identity) |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | enables Application Insights |
| `App__PublicUrl` | used in password-reset links |
| `Cors__AllowedOrigins__0` | only if the SPA is hosted elsewhere |
