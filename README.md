# Campus Events Management System (CEMS)

Course Project 1: a server-rendered ASP.NET Core MVC application with a SQL Server-backed public event catalog.

## Prerequisites

- .NET 10 SDK
- SQL Server LocalDB on Windows, or an instructor-approved SQL Server Development instance

## Configure the Development database

The Development connection is read from User Secrets. From the solution folder, initialize and set it for your SQL Server instance:

```cmd
dotnet user-secrets init --project src\CampusEvents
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

Tests create isolated, uniquely named SQL Server databases from the project's migrations. They use LocalDB by default. If your instructor provides a dedicated test SQL Server, set `CEMS_TEST_SQLSERVER` to its connection string targeting `master`; do not point it at your Development database.

```cmd
dotnet test
```

See [docs/traceability.md](docs/traceability.md) for requirement coverage and verification status.
