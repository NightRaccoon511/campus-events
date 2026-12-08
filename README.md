# Campus Events Management System (CEMS)

Course Project 1: a server-rendered ASP.NET Core MVC application.

**Lesson 1 checkpoint:** `/Events` connects conventional routing, a controller-supplied string, Razor rendering, shared navigation, and project-owned CSS.

## Prerequisites

- .NET 10 SDK

## Run from the solution folder

```cmd
dotnet build
dotnet test
dotnet run --project src/CampusEvents
```

The application currently serves Home (`/`), Events (`/Events`), and Privacy (`/Home/Privacy`). The Events page displays a temporary preview; it is not database-backed yet.

To use the HTTPS launch profile, trust the local development certificate once:

```cmd
dotnet dev-certs https --trust
```

Then run:

```cmd
dotnet run --project src/CampusEvents --launch-profile https
```

See [docs/traceability.md](docs/traceability.md) for implementation status and verification evidence.
