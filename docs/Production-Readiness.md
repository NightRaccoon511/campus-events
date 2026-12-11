# CEMS production-readiness register

Operational decisions and evidence needed to run CEMS safely. These are not SRS requirements; SRS status lives in [Project1-Traceability.md](Project1-Traceability.md). No secret values, connection strings or participant data belong in this file.

Status values: `VERIFIED`, `NOT VERIFIED`, `INCONCLUSIVE`, `NOT APPLICABLE`, `BLOCKED—HOST NOT SPECIFIED`, `BLOCKED—POLICY UNDECIDED`.

Owner names are roles. Where the role belongs to the instructor or institution and nobody has been named, the entry says so instead of inventing a person.

## Control register

| Control ID | Owner | Environment and artifact | Check / observation | Status | Decision or next action |
| --- | --- | --- | --- | --- | --- |
| OPS-ACCOUNT — abuse prevention and Identity policy | Application maintainer (student developer) | `account-post` fixed-window policy on `AccountController.Login`/`Register` POST; 5 requests per 60 s per path and remote address (lab values, configurable through `AccountRateLimit:PermitLimit` / `AccountRateLimit:WindowSeconds`) | 2026-12-09 automated test: allowed requests, 429 with `Retry-After`, no user row on rejected create, recovery after the window | VERIFIED (local test host) | Production budget and lockout policy: see Identity lockout decision below |
| OPS-HTTP-LOG — metadata-only request diagnostics | Application maintainer; host operator for the sink | `AddHttpLogging` with method, path, status and duration only; category enabled at Information in `appsettings.Development.json` | 2026-12-09 automated test (200 / 429 / 500 entries, no password, token, query value or cookie name); Development terminal showed GET `/Events` 200 | VERIFIED (local) | 2026-12-10 host: Container Apps environment created with logs **not saved** (no Log Analytics workspace, to avoid cost); only the real-time console stream is available. Retention: none |
| OPS-SQL / OPS-PRIV — SQL and privileged identity separation | Deployment operator / DBA (not assigned) | Runtime vs migration SQL principals | 2026-12-10 Azure SQL `cemsdb`: migrations applied with the SQL server administrator from the operator machine (temporary environment variable, removed afterwards); contained user `cems_runtime` created with `db_datareader` and `db_datawriter` only; the hosted app connects as `cems_runtime` and the catalog query succeeded | PARTIAL | Runtime has no DDL/owner rights. The migration principal is the server administrator (no separate migrator user). Firewall exception below |
| OPS-SECRETS — secrets, sessions, keys, proxy | Host operator (not assigned) | Connection string, seed credentials, Data Protection key ring, cookie and TLS settings | 2026-12-10 host: connection string stored as a Container Apps secret (`db-connection`) referenced by `ConnectionStrings__DefaultConnection`; Development seed credentials not present; HTTPS-only ingress (insecure connections not allowed); `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` so the app sees the HTTPS scheme behind the ingress | PARTIAL | Data Protection key ring is **not persisted**: keys live in the container and are lost when it restarts or scales to zero, which signs users out and invalidates open forms. Max replicas fixed at 1 so all requests share one key ring. Persistent key storage: pending |
| OPS-DATA — data inventory and security events | Data/privacy owner (instructor / institution, not assigned) | Data inventory below; security events for Organizer grant/remove and Administrator cancel | 2026-12-09 automated test: grant event has actor/target IDs and outcome, no email or password | NOT VERIFIED | Retention and access decision required |
| OPS-SUPPLY — dependency advisories and artifact | Release maintainer (student developer) | NuGet package graph; Release ZIP and SHA-256 | 2026-12-09 local `dotnet publish -c Release` succeeded; ZIP SHA-256 `DF048EB25F2A239624B348557200019676EEF3EE75B22DE8280E493C11A38263`. 2026-12-09 `dotnet list package --vulnerable --include-transitive` (sources: nuget.org and the local SDK feed): no vulnerable packages in `CampusEvents` or `CampusEvents.Tests` | VERIFIED (local, 2026-12-09) | CI run on pull request #1 (commit `928c734`) passed, including the vulnerable-package listing and the Release package; repeat for each release commit because advisories change over time |
| OPS-RECOVERY — backup, SOP, runbook, playbook | DBA / operations / security owner (not assigned) | [Operations-SOP.md](Operations-SOP.md), [Recovery-and-Incident-Response.md](Recovery-and-Incident-Response.md) | Documents written; no restore rehearsal or tabletop recorded | NOT VERIFIED | Approve RPO/RTO and run a tabletop |
| OPS-TIME — application time zone and DST | Instructor / institution (not assigned) | `TimeProvider.GetLocalNow()`, `datetime2` wall-clock values | Development host runs in America/La_Paz (UTC−04:00, no DST); tests use a fixed UTC−04 zone. 2026-12-10 hosted container: `TZ=America/Puerto_Rico` (UTC−04:00, no DST), chosen because the institution is in Puerto Rico | PARTIAL—POLICY NOT APPROVED | Instructor / institution confirmation of the campus zone still required |

## Identity lockout decision

`AccountController.Login` still calls `PasswordSignInAsync(..., isPersistent: false, lockoutOnFailure: false)`. Failed passwords do not lock accounts. Request volume is limited by OPS-ACCOUNT instead. This keeps the inherited behavior and avoids letting someone lock other people out, at the cost of no per-account guessing limit. Changing it requires choosing a threshold and duration, adding lockout tests and keeping the generic "Invalid login attempt." message. Status: kept as is, pending the policy owner.

Known limits of the current rate limit: all clients behind one campus NAT share an address budget; without a trusted proxy configuration the address may be the proxy's; a multi-instance deployment would need a shared or upstream limit.

## Configuration inventory

| Configuration or asset | Development source | Production owner or source | Required review |
| --- | --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | User Secrets (`localhost\SQLEXPRESS`, `CampusEventsDb`) | Host secret store or managed identity | Correct target, encrypted transport, least-privilege login |
| `SeedAccounts:Organizer:*`, `SeedAccounts:Administrator:*` | User Secrets, used only when the environment is Development | Not deployed | Seeding stays gated by `IsDevelopment()` |
| `CEMS_TEST_SQLSERVER` | Environment variable or User Secret, targets `master` | Not deployed; CI uses LocalDB | Never point at an application database |
| `ASPNETCORE_ENVIRONMENT` | `launchSettings.json` (Development) | Host configuration (`Production`) | Enables the exception handler and HSTS |
| `AccountRateLimit:*` | Defaults in code (5 / 60 s) | Host configuration if changed | Budget fits real traffic and shared networks |
| Application time zone | Host local zone | Policy owner | See OPS-TIME |
| Identity application cookie | Defaults plus `LoginPath` / `AccessDeniedPath` | Application / deployment owner | `Secure` over HTTPS, `HttpOnly`, `SameSite`, lifetime |
| Data Protection key ring | Local user profile | Protected persistent storage and key custodian | Survives restarts; shared across instances |
| Proxy, TLS, ports, SQL network | Local machine | Infrastructure operator | Trusted forwarders only; restricted SQL access |

## Privilege matrix

| Authority | CEMS responsibility | Privileges that belong elsewhere |
| --- | --- | --- |
| Application runtime SQL principal | Run the EF Core and Identity queries and writes of normal requests | Server administration, schema migration, `db_owner`, `sa` |
| Migration / deployment SQL principal | Apply reviewed EF Core migrations during authorized releases | Everyday web requests |
| SQL Server instance administrator / DBA | Manage the instance, provision accounts, backups and restores | Being the application's connection identity |
| Identity / security authority | Approve privileged-user provisioning when separation of duties is required | Automatic equivalence with the CEMS Administrator role |
| Data / privacy owner | Approve access to registration data, retention and disclosure | Authority merely from knowing a database password |

The CEMS `Administrator` role is an application role, not SQL Server `sysadmin`. An Administrator can currently grant Organizer to its own account (Lesson 8 behavior); this is acceptable for the classroom scope but is not independent separation of duties.

## Data inventory

| Data or association | Used for | Ordinary authorized audience | Exposure and retention question |
| --- | --- | --- | --- |
| `ApplicationUser.DisplayName`, `Email` | Sign-in, display, registration roster | Account holder; owning Organizer roster; dual-role Organizer+Administrator | Screenshots and test evidence must not keep real participant details |
| Identity role membership | Authorization | Server; Administrators managing Organizer access | Who reviews grants and removals? |
| `Event.OrganizerId` | Ownership decisions | Server; management views | Not shown in error pages or logs beyond IDs |
| `Registration` (user, Event, `CreatedAt`) | Current registrations, capacity, My Registrations | Participant (own); owning Organizer | Retention after an Event: undecided (privacy owner) |
| Security events | Accountability for privileged actions | Restricted log readers | Retention and tamper protection: undecided |
| SQL backups and exported diagnostics | Recovery and verification | Designated operators | Storage, encryption and disposal: undecided |

## Security-event schema

`occurred_at_utc | actor_user_id | action | target_type | target_id | outcome | request_or_trace_id`

Implemented events (structured `ILogger` messages; the logging provider adds the UTC timestamp):

| Action | Where | Target |
| --- | --- | --- |
| `OrganizerGrant` | `AdminUsersController.GrantOrganizer`, after a successful `AddToRoleAsync` | User |
| `OrganizerRemove` | `AdminUsersController.RemoveOrganizer`, after a successful `RemoveFromRoleAsync` | User |
| `AdminEventCancel` | `AdminController.CancelEvent`, after commit | Event |

Not implemented: events for denied attempts, foreign-roster access and failed-login patterns.

## Static assets

`Program.cs` keeps `MapStaticAssets()` with `.WithStaticAssets()` on the default route and also keeps `UseStaticFiles()` from earlier lessons. Fingerprinted URLs, cache headers and compression of the published Release build: NOT VERIFIED (Lesson 10, on the host).

## Readiness decision

| Control | Responsible owner | Evidence / location | Decision or outstanding action |
| --- | --- | --- | --- |
| HTTP / account abuse control | Application maintainer | Automated test, this file | Lab budget verified; production budget pending |
| Application and SQL privileges | Deployment operator / DBA | Privilege matrix | Runtime principal separated (`cems_runtime`); migrations run by the server administrator |
| Sessions and key ring | Host security owner | Configuration inventory | Key ring not persisted (see OPS-SECRETS); pending |
| Participant information | Data / privacy owner | Data inventory, security-event test | Access and retention decision pending |
| Database recovery | DBA / backup operator | Recovery document | RPO/RTO and rehearsal pending |
| Incident response | Security / operations owner | Recovery document, playbook | Owners and tabletop pending |

## Lesson 10 hosted environment (2026-12-10)

No secret values are recorded here. Subscription and resource IDs are kept private.

| Item | Value |
| --- | --- |
| Subscription | Azure for Students (full offer, not Starter); $100 credit; budget `cems-budget` $10/month with 50 % and 100 % email alerts |
| Allowed regions (policy `sys.regionrestriction`) | northcentralus, switzerlandnorth, belgiumcentral, francecentral, brazilsouth |
| Resource group | `rg-cems-ecotto` (metadata region East US) |
| Azure SQL logical server | `sql-cems-ecotto`, France Central, SQL authentication, TLS 1.2 minimum, Defender not enabled |
| Database | `cemsdb`, General Purpose serverless, **free offer** (100,000 vCore-seconds, 32 GB data, 32 GB backup per month), auto-pause when the free amount is used, overage billing disabled, locally redundant backups |
| SQL network | Public endpoint, selected networks; one client IP rule for the operator machine; **exception: "Allow Azure services and resources to access this server" enabled** (see below) |
| Application host | Azure Container Apps `cems-ecotto`, environment `cems-env` (Consumption, Express), France Central, 0.5 vCPU / 1 GiB, min 0 / max 1 replicas, external HTTPS ingress, target port 8080 |
| Image | `ghcr.io/nightraccoon511/campus-events:latest` (also tagged with the commit SHA), public package, built by the `CEMS Container Image` workflow after the CI job passes |
| Live URL | https://cems-ecotto.redcoast-4cef2f34.francecentral.azurecontainerapps.io |
| App settings | `ASPNETCORE_ENVIRONMENT=Production`, `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, `TZ=America/Puerto_Rico`, `ConnectionStrings__DefaultConnection` → secret `db-connection` |
| Cost observed | $0.00 at the time of deployment |

### Why App Service was not used

The lesson specifies a Windows App Service on the Free F1 plan. In this subscription the App Service quota was **0** for F1 (and for B1) in every allowed region. The automatic quota requests for F1 and B1 in France Central were refused ("Unsuccessful"). A support request would take days, past the delivery date. Azure Container Apps does not use that quota and has a monthly free grant, so the same tested application was packaged as a container and deployed there. Nothing in the application's behaviour changed.

### Regions tried

| Resource | Region | Result |
| --- | --- | --- |
| SQL server | East US, West US 2 | Refused: subscription has no access to create a server in the region |
| SQL server | Central US | Passed the form; deployment refused by the allowed-regions policy |
| SQL server | Brazil South | Not completed |
| SQL server | France Central | **Created** |
| App Service F1 / B1 | France Central (and all allowed regions for F1) | Quota 0; requests refused |
| Container Apps | West US 2 (portal default) | Corrected before creation |
| Container Apps | France Central | **Created** |

### Accepted exception: SQL firewall

The Express Container Apps environment has no fixed outbound IP address, so a narrow IP rule for the app is not possible. "Allow Azure services and resources to access this server" was enabled. Any Azure-hosted client can now attempt a connection, but it still needs valid SQL credentials; the app's credential (`cems_runtime`) can only read and write rows. Remove the exception if the host moves to an environment with stable outbound addresses or private networking.

### First Administrator (production bootstrap)

`Data/ProductionAdminBootstrap.cs` creates the first Administrator only when both `AdminBootstrap__Email` and `AdminBootstrap__Password` are present, only when no Administrator exists, and never changes an existing account. Covered by three automated tests. On 2026-12-10 both values were supplied as Container Apps secrets. The first start did not create the account (cause not determined; logs are not retained). After the secret values were re-checked and a new revision started, the Administrator could sign in. Both environment variables and both secrets were then **removed** and a new revision deployed; the catalog still loaded.
