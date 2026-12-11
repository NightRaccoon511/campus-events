# Campus Events Management System (CEMS)

Course Project 1: a server-rendered ASP.NET Core MVC application (.NET 10, EF Core 10, ASP.NET Core Identity) with a SQL Server-backed event catalog, Participant registrations, Organizer event management and Administrator tools.

**Live deployment:** https://cems-ecotto.redcoast-4cef2f34.francecentral.azurecontainerapps.io

**Requirements Traceability Matrix:** [RTM.md](RTM.md)

## Clone, build and test

```cmd
git clone https://github.com/NightRaccoon511/campus-events.git
cd campus-events
dotnet restore
dotnet build
dotnet test
```

`dotnet test` creates temporary, uniquely named SQL Server databases from the migrations and deletes them afterwards. By default it uses SQL Server LocalDB (`(localdb)\MSSQLLocalDB`); to use another SQL Server, set `CEMS_TEST_SQLSERVER` to a connection string that targets `master` (see [Tests](#tests)).

## Prerequisites

- .NET 10 SDK (the projects target `net10.0`)
- One SQL Server for Development:
  - SQL Server Express, for example `localhost\SQLEXPRESS`, or
  - SQL Server LocalDB on Windows, or
  - an instructor-approved SQL Server Development instance

## Configure the Development database

The project already has a User Secrets ID. From the solution folder, set the Development connection for your SQL Server instance.

SQL Server Express:

```cmd
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost\SQLEXPRESS;Database=CampusEventsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True" --project src\CampusEvents
```

LocalDB:

```cmd
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=CampusEventsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True" --project src\CampusEvents
```

For another SQL Server instance, use the connection details supplied by your instructor. Keep connection strings and credentials out of committed configuration files.

## Development accounts

Lesson 4 adds ASP.NET Core Identity, registration and login, protected Participant access, development-only Organizer and Administrator role seeding, and HTTP authentication checks. Before running the app in Development, set each of these four User Secrets values to your two chosen emails and two different strong passwords:

```cmd
dotnet user-secrets set "SeedAccounts:Administrator:Email" "admin@campus.local" --project src\CampusEvents
dotnet user-secrets set "SeedAccounts:Administrator:Password" "CHOOSE-A-UNIQUE-STRONG-PASSWORD" --project src\CampusEvents
dotnet user-secrets set "SeedAccounts:Organizer:Email" "organizer@campus.local" --project src\CampusEvents
dotnet user-secrets set "SeedAccounts:Organizer:Password" "CHOOSE-ANOTHER-UNIQUE-STRONG-PASSWORD" --project src\CampusEvents
```

Replace both password examples with different passwords meeting the configured policy. User Secrets stay outside the repository; do not commit or share them. Seeding runs only in the Development environment.

## Build, migrate, and run

```cmd
dotnet tool restore
dotnet build
dotnet ef database update --project src\CampusEvents --startup-project src\CampusEvents
dotnet run --project src\CampusEvents
```

The Development startup initializer inserts its sample organizer, categories, and events without replacing existing records. Browse `/Events` for Published upcoming events and open an event to view its Details page.

## Tests

Tests create isolated, uniquely named SQL Server databases from the project's migrations. Set the optional `CEMS_TEST_SQLSERVER` user secret or environment variable to a SQL Server connection targeting `master`; the fixture never reads the Development database connection. Without this setting, it falls back to `(localdb)\MSSQLLocalDB`. Never point the test connection at a shared or production database.

```cmd
dotnet test
```

When using SQL Server Express instead of LocalDB, configure a separate test connection once:

```cmd
dotnet user-secrets set "CEMS_TEST_SQLSERVER" "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;TrustServerCertificate=True" --project src\CampusEvents
```

Or set it only for the current PowerShell window and run the Release tests:

```powershell
$env:CEMS_TEST_SQLSERVER = 'Server=localhost\SQLEXPRESS;Database=master;Integrated Security=True;TrustServerCertificate=True'
dotnet test -c Release
```

## Lesson 9: operational behavior

- **Account request limit.** Login and Register POSTs share the `account-post` limit: 5 requests per 60 seconds for each page and client address (lab values). Extra requests get HTTP 429 with a `Retry-After` header and the message "Too many attempts. Please try again later." The values can be changed with `AccountRateLimit:PermitLimit` and `AccountRateLimit:WindowSeconds`. Failed passwords still do not lock accounts; see [Production-Readiness.md](docs/Production-Readiness.md).
- **Request logging.** HTTP logging records only the method, path, status code and duration. In Development these lines appear in the terminal running `dotnet run`. Request bodies, query strings, headers and cookies are not logged.
- **Error page.** Outside Development, unexpected errors show a generic "Something went wrong" page with HTTP 500 and a reference number, without technical details.
- **Security events.** Organizer role grants and removals and Administrator Event cancellations write a short log entry with user and target IDs, never emails or passwords.
- **Event lifecycle consistency.** Publish, Cancel, Administrator Cancel and Participant registration Cancel lock the Event row inside a transaction before checking its state, so they see changes that a concurrent edit has committed.

## Release package

Continuous integration (`.github/workflows/cems-ci.yml`) builds, runs the SQL Server tests and creates a Release package for pull requests to `main` and for manual runs. To create the package locally:

```powershell
dotnet publish src\CampusEvents\CampusEvents.csproj -c Release -o artifacts\publish
Compress-Archive -Path artifacts\publish\* -DestinationPath artifacts\CampusEvents-release.zip -Force
Get-FileHash artifacts\CampusEvents-release.zip -Algorithm SHA256
```

Record the SHA-256 value with the source commit in [Operations-SOP.md](docs/Operations-SOP.md). The `artifacts` folder is not committed.

## CI / CD (GitHub Actions)

| Workflow | File | Runs when | What it does |
| --- | --- | --- | --- |
| CEMS CI | `.github/workflows/cems-ci.yml` | Pull request to `main`, or **Actions → CEMS CI → Run workflow** | Restore, Release build, all SQL Server (LocalDB) tests, vulnerable-package listing, Release ZIP + SHA-256 |
| CEMS CD | `.github/workflows/cems-cd.yml` | Push to `main`, or **Actions → CEMS CD → Run workflow** | Runs CEMS CI first; if it passes, publishes the container image to `ghcr.io`, deploys that exact image to Azure Container Apps (OpenID Connect login, no stored Azure password) and smoke-tests `/Events` on the live URL |

The CD job needs these GitHub repository secrets (identifiers only, no passwords): `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`. They belong to a user-assigned managed identity with a federated credential for this repository's `main` branch and the Contributor role on the Container App only.

## Deploy (first-time setup)

1. Provision the Azure SQL free database and the Azure Container App as described in [docs/Operations-SOP.md](docs/Operations-SOP.md).
2. Apply the migrations to the Azure SQL database with the server administrator (`dotnet ef database update`, connection supplied through a temporary environment variable).
3. Create the limited runtime SQL user and store the runtime connection string as the Container App secret `db-connection`, referenced by `ConnectionStrings__DefaultConnection`.
4. Create the first Administrator once with the temporary `AdminBootstrap__Email` / `AdminBootstrap__Password` settings, then remove them.
5. Merge to `main`: **CEMS CD** tests, publishes and deploys automatically.

## Lesson 10: live deployment

The application runs on Azure Container Apps (France Central) with an Azure SQL free database:
https://cems-ecotto.redcoast-4cef2f34.francecentral.azurecontainerapps.io

- `.github/workflows/cems-cd.yml` runs the CI quality gate and, if it passes, publishes the container image `ghcr.io/nightraccoon511/campus-events` and deploys it to the Container App.
- The hosted app reads `ConnectionStrings__DefaultConnection` from a Container Apps secret and connects with a limited SQL user.
- The first hosted Administrator is created once by `ProductionAdminBootstrap` from temporary `AdminBootstrap__Email` / `AdminBootstrap__Password` settings, which are removed afterwards.
- Azure App Service was not available in the Azure for Students subscription (quota 0). The full procedure and its reasons are in [Operations-SOP.md](docs/Operations-SOP.md) and [Production-Readiness.md](docs/Production-Readiness.md).

## Documentation

- [Project1-Traceability.md](docs/Project1-Traceability.md): consolidated requirement and acceptance status, with links to every lesson's record
- [Production-Readiness.md](docs/Production-Readiness.md): configuration, privileges, data inventory, security events and operational controls
- [Operations-SOP.md](docs/Operations-SOP.md): deployment procedure and release record
- [Recovery-and-Incident-Response.md](docs/Recovery-and-Incident-Response.md): outage runbook, restore procedure and incident playbook
- [traceability.md](docs/traceability.md): original Lessons 1–3 record
