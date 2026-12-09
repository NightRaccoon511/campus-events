# Campus Events Management System (CEMS)

Course Project 1: a server-rendered ASP.NET Core MVC application with a SQL Server-backed public event catalog.

## Prerequisites

- .NET 10 SDK
- SQL Server LocalDB on Windows, or an instructor-approved SQL Server Development instance

## Configure the Development database

The project already has a User Secrets ID. From the solution folder, set the Development connection for your SQL Server instance:

```cmd
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=CampusEventsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True" --project src\CampusEvents
```

For another SQL Server instance, use the connection details supplied by your instructor. Keep connection strings and credentials out of committed configuration files.

## Build, migrate, and run

```cmd
dotnet tool restore
dotnet build
dotnet ef database update --project src\CampusEvents --startup-project src\CampusEvents
dotnet run --project src\CampusEvents
```

The Development startup initializer inserts its sample organizer, categories, and events without replacing existing records. Browse `/Events` for Published upcoming events and open an event to view its Details page.

## Tests

Tests create isolated, uniquely named SQL Server databases from the project's migrations. Set the optional CEMS_TEST_SQLSERVER user secret or environment variable to a SQL Server connection targeting master; the fixture never reads the Development database connection. Without this setting, it falls back to (localdb)\MSSQLLocalDB. Never point the test connection at a shared or production database.

```cmd
dotnet test
```

When using SQL Server Express instead of LocalDB, configure a separate test connection once:

```cmd
dotnet user-secrets set "CEMS_TEST_SQLSERVER" "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;TrustServerCertificate=True" --project src\CampusEvents
```

Lesson 4 adds ASP.NET Core Identity, registration and login, protected Participant access, development-only Organizer and Administrator role seeding, and HTTP authentication checks. Before running the app in Development, set each of these four User Secrets values to your two chosen emails and two different strong passwords:

```cmd
dotnet user-secrets set "SeedAccounts:Administrator:Email" "admin@campus.local" --project src\CampusEvents
dotnet user-secrets set "SeedAccounts:Administrator:Password" "CHOOSE-A-UNIQUE-STRONG-PASSWORD" --project src\CampusEvents
dotnet user-secrets set "SeedAccounts:Organizer:Email" "organizer@campus.local" --project src\CampusEvents
dotnet user-secrets set "SeedAccounts:Organizer:Password" "CHOOSE-ANOTHER-UNIQUE-STRONG-PASSWORD" --project src\CampusEvents
```

Replace both password examples with different passwords meeting the configured policy. User Secrets stay outside the repository; do not commit or share them.

See [docs/traceability.md](docs/traceability.md) for requirement coverage and verification status.
