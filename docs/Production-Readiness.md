# CEMS production-readiness register

Operational decisions and evidence needed to run CEMS safely. These are not SRS requirements; SRS status lives in [Project1-Traceability.md](Project1-Traceability.md). No secret values, connection strings or participant data belong in this file.

Status values: `VERIFIED`, `NOT VERIFIED`, `INCONCLUSIVE`, `NOT APPLICABLE`, `BLOCKED—HOST NOT SPECIFIED`, `BLOCKED—POLICY UNDECIDED`.

Owner names are roles. Where the role belongs to the instructor or institution and nobody has been named, the entry says so instead of inventing a person.

## Control register

| Control ID | Owner | Environment and artifact | Check / observation | Status | Decision or next action |
| --- | --- | --- | --- | --- | --- |
| OPS-ACCOUNT — abuse prevention and Identity policy | Application maintainer (student developer) | `account-post` fixed-window policy on `AccountController.Login`/`Register` POST; 5 requests per 60 s per path and remote address (lab values, configurable through `AccountRateLimit:PermitLimit` / `AccountRateLimit:WindowSeconds`) | 2026-12-09 automated test: allowed requests, 429 with `Retry-After`, no user row on rejected create, recovery after the window | VERIFIED (local test host) | Production budget and lockout policy: see Identity lockout decision below |
| OPS-HTTP-LOG — metadata-only request diagnostics | Application maintainer; host operator for the sink | `AddHttpLogging` with method, path, status and duration only; category enabled at Information in `appsettings.Development.json` | 2026-12-09 automated test (200 / 429 / 500 entries, no password, token, query value or cookie name); Development terminal showed GET `/Events` 200 | VERIFIED (local) | Host log sink, readers and retention: BLOCKED—HOST NOT SPECIFIED |
| OPS-SQL / OPS-PRIV — SQL and privileged identity separation | Deployment operator / DBA (not assigned) | Runtime vs migration SQL principals | Development uses one Windows-integrated login | BLOCKED—HOST NOT SPECIFIED | Create separate runtime and migration principals on the approved host (Lesson 10) |
| OPS-SECRETS — secrets, sessions, keys, proxy | Host operator (not assigned) | Connection string, seed credentials, Data Protection key ring, cookie and TLS settings | Development secrets are in User Secrets; production values not defined | BLOCKED—HOST NOT SPECIFIED | Decide key-ring storage and cookie/TLS settings on the host |
| OPS-DATA — data inventory and security events | Data/privacy owner (instructor / institution, not assigned) | Data inventory below; security events for Organizer grant/remove and Administrator cancel | 2026-12-09 automated test: grant event has actor/target IDs and outcome, no email or password | NOT VERIFIED | Retention and access decision required |
| OPS-SUPPLY — dependency advisories and artifact | Release maintainer (student developer) | NuGet package graph; Release ZIP and SHA-256 | 2026-12-09 local `dotnet publish -c Release` succeeded; ZIP SHA-256 `DF048EB25F2A239624B348557200019676EEF3EE75B22DE8280E493C11A38263`. 2026-12-09 `dotnet list package --vulnerable --include-transitive` (sources: nuget.org and the local SDK feed): no vulnerable packages in `CampusEvents` or `CampusEvents.Tests` | VERIFIED (local, 2026-12-09) | CI run on pull request #1 (commit `928c734`) passed, including the vulnerable-package listing and the Release package; repeat for each release commit because advisories change over time |
| OPS-RECOVERY — backup, SOP, runbook, playbook | DBA / operations / security owner (not assigned) | [Operations-SOP.md](Operations-SOP.md), [Recovery-and-Incident-Response.md](Recovery-and-Incident-Response.md) | Documents written; no restore rehearsal or tabletop recorded | NOT VERIFIED | Approve RPO/RTO and run a tabletop |
| OPS-TIME — application time zone and DST | Instructor / institution (not assigned) | `TimeProvider.GetLocalNow()`, `datetime2` wall-clock values | Development host runs in America/La_Paz (UTC−04:00, no DST); tests use a fixed UTC−04 zone | BLOCKED—POLICY UNDECIDED | An approved campus zone and DST policy is needed before relying on the host's local zone |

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
| Application and SQL privileges | Deployment operator / DBA | Privilege matrix | Runtime vs migration principals pending (Lesson 10) |
| Sessions and key ring | Host security owner | Configuration inventory | Storage and recovery pending (Lesson 10) |
| Participant information | Data / privacy owner | Data inventory, security-event test | Access and retention decision pending |
| Database recovery | DBA / backup operator | Recovery document | RPO/RTO and rehearsal pending |
| Incident response | Security / operations owner | Recovery document, playbook | Owners and tabletop pending |
