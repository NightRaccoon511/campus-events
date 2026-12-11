# RTM — CEMS Requirements Traceability Matrix

Completed SRS requirement traceability matrix for Project 1 (Lessons 1–10). Each row links an SRS requirement or acceptance criterion to its implementation, its verification evidence and its status. Statuses are recorded honestly: a requirement is VERIFIED only where the check was actually observed; anything not observed is marked PARTIAL, PENDING or NOT EXECUTED.

This file is the current matrix (updated 2026-12-11 after the first automated deployment from `main`). [docs/Project1-Traceability.md](docs/Project1-Traceability.md) keeps the Lesson 9–10 working record.

This record consolidates Lessons 1–10. Earlier lesson records keep their original dates and environments and are linked rather than copied:
[Lessons 1–3](docs/traceability.md) · [Lesson 3](docs/lesson-03-traceability.md) · [Lesson 4](docs/lesson-04-traceability.md) · [Lesson 5](docs/lesson-05-traceability.md) · [Lesson 6](docs/lesson-06-traceability.md) · [Lesson 7](docs/lesson-07-traceability.md) · [Lesson 8](docs/lesson-08-traceability.md)

Operational controls that are not SRS requirements are tracked separately in [Production-Readiness.md](docs/Production-Readiness.md).

## Requirement status legend

- PLANNED: requirement-related implementation is scheduled.
- DEFERRED: requirement-related work has an explicit approved deferral.
- PARTIAL: only part of the required scope is complete or supported by observed results.
- IMPLEMENTED—UNVERIFIED: implementation exists; the relevant observed check is outstanding.
- VERIFIED FOR LESSON SLICE: a bounded behavior has been observed successfully.
- FAILED: an executed check did not meet its expected result.

Pending procedures stay in the evidence column until they are executed and their observed results are recorded.

## Project adaptations

The Lesson 9 guide uses the names `Cems`, `Cems.slnx`, `src/Cems` and the `net11.0` target. This repository uses `CampusEvents`, `CampusEvents.sln`, `src/CampusEvents`, `tests/CampusEvents.Tests` and `net10.0` with EF Core / Identity packages 10.0.13. Commands and code were adapted to these names; the target framework was not changed.

## Lesson 9 evidence context

| Date | Environment / dataset | Procedure | Observed outcome | Commit |
| --- | --- | --- | --- | --- |
| 2026-12-09 | Windows, .NET 10 SDK, SQL Server Express `localhost\SQLEXPRESS`; tests use isolated GUID-named databases | `dotnet build` | Build succeeded (CampusEvents and CampusEvents.Tests, net10.0) | `lesson-09` branch, before commit |
| 2026-12-09 | Same | `dotnet test -c Release` with `CEMS_TEST_SQLSERVER` targeting `master` | 95 total, 95 passed, 0 failed, 0 skipped (87 inherited + 8 new Lesson 9 cases) | Same |
| 2026-12-09 | Same | `dotnet publish src\CampusEvents\CampusEvents.csproj -c Release`, `Compress-Archive`, `Get-FileHash -Algorithm SHA256` | Publish succeeded (net10.0); `CampusEvents-release.zip` SHA-256 `DF048EB25F2A239624B348557200019676EEF3EE75B22DE8280E493C11A38263` | Same |
| 2026-12-09 | Same | `dotnet list package --vulnerable --include-transitive` | No vulnerable packages reported for `CampusEvents` or `CampusEvents.Tests` (direct and transitive) | Same |
| 2026-12-09 | GitHub Actions `windows-2022` runner, .NET 10 SDK, SQL Server LocalDB | `CEMS CI / build-test-package` on pull request #1 (`lesson-09` → `main`) | All checks passed in about 8 minutes: restore, Release build, SQL Server tests, vulnerable-package listing, publish, ZIP and SHA-256 | `928c734` |
| 2026-12-09 | Development run, `CampusEventsDb` | Browsed `/Events`; read terminal output | HTTP logging entry: Method GET, Path `/Events`, StatusCode 200, Duration ≈ 9 ms; EF command log showed the filtered `COUNT(*)` and an `OFFSET … FETCH NEXT` page query with parameter values shown as `?` | Same |

New Lesson 9 automated cases (all in `OrganizerEventHttpTests.cs`):

| Test | What it checks |
| --- | --- |
| `AccountPosts_ExceedingBudget_Return429_AndRecoverAfterWindow` | With a 2-request / 2-second test budget: two account creations succeed, the third returns 429 with `Retry-After` and "Too many attempts", and its user row is not created; Login keeps its own budget; creation works again after the window |
| `UnexpectedFault_ReturnsGeneric500WithoutTechnicalDetails` | A test-only fault in the non-Development `Testing` host returns HTTP 500 with the generic page and no exception message, type or stack; `/Home/Error` also returns 500 |
| `HttpLogging_RecordsStatusMetadata_WithoutSensitiveValues` | Captured HTTP logging contains `/Events` 200, the fault path 500 and `/Account/Login` 429; none of the entries contain the fictional password, the query-string value, the anti-forgery token or cookie names |
| `OrganizerGrant_WritesBoundedSecurityEvent` | A successful Organizer grant writes one `OrganizerGrant … Succeeded` event with the server-resolved actor ID and target ID, and without the participant email or password |
| `LifecycleWriters_WaitForEventLock_AndUseCommittedState` (4 cases: publish, cancel, admin-cancel, registration-cancel) | A competing transaction holds the Event-row lock; SQL Server `sys.dm_exec_requests` shows the HTTP request blocked on it; the competing writer commits a past start time; the request then refuses and the Event / Registration rows stay unchanged |

Interleaving scope: only the "competing Edit holds the lock first" order was forced. The reverse order (lifecycle command commits first, Edit second) is covered by the existing sequential lifecycle and Edit tests, not by a forced schedule. These tests cover selected schedules, not every possible interleaving.

## Requirement and acceptance records

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-001`, `FR-SRH-001`–`FR-SRH-009`, `AC-001` | `EventsController.Index`/`Details`, `EventSearchViewModel`, Index/Details views | Lessons 2–3, 6–7 tests and browser checks; Lesson 9 EF log shows filtering, count and `OFFSET/FETCH` in SQL; 95/95 passed | VERIFIED FOR LESSON SLICE | Deployed catalog checked 2026-12-10 and 2026-12-11 (see Lesson 10 tables). Filtering and paging are covered by the automated tests; a live 25/50 page-size pass with many Events is not separately recorded |
| `UC-002`, `FR-ACC-001`–`FR-ACC-007`, `AC-002` | `AccountController`, Identity, cookie configuration | Lesson 4 HTTP tests; Lesson 9 account rate-limit test; 95/95 passed | VERIFIED FOR LESSON SLICE | Deployed: new account creation and sign-in for Administrator, Organizer and Participant worked (2026-12-10, reported by the student) |
| `UC-005`, `FR-EVT-001`–`FR-EVT-011`, `BR-EVT-001`–`BR-EVT-010`, `AC-003` | Event forms and owner-scoped lifecycle actions; Lesson 9 Event-row lock on Publish and Cancel | Lessons 5–7 tests and browser checks; Lesson 9 lock tests | VERIFIED FOR LESSON SLICE | Deployed: Organizer created, published and edited an Event (2026-12-10, reported by the student). Cancel and draft delete are covered by the automated tests |
| `UC-003`, `UC-004`, `FR-REG-001`–`FR-REG-008`, `AC-004` | `RegistrationService`, `RegistrationsController`; Lesson 9 locked Registration Cancel | Lesson 7 tests and browser flow; Lesson 9 registration-cancel lock test | VERIFIED FOR LESSON SLICE | Deployed: Participant registered for an Event and it appears in My Registrations (2026-12-10, reported by the student). Cancellation and full-Event refusal are covered by the automated tests |
| `BR-REG-002`–`BR-REG-004`, `BR-EVT-009`, `BR-CAT-001`–`BR-CAT-002`, `AC-005` | SQL Server constraints, unique indexes, Event-row transaction (`EventWriteLock`) | Lessons 2, 7, 8 relational tests; Lesson 9 lock tests | VERIFIED FOR LESSON SLICE | Separate manual two-session lock observation from Lesson 7: NOT EXECUTED |
| `UC-006`, `FR-REG-009`, `FR-REG-010`, `AC-006` | `EventsController.Registrations` | Lesson 8 owner / foreign / dual-role HTTP test and browser check | VERIFIED FOR LESSON SLICE | |
| `UC-007`, `UC-008`, `FR-ADM-001`–`FR-ADM-007`, `AC-007` | Admin, AdminUsers, AdminCategories; Lesson 9 locked Admin cancel and security events | Lesson 8 tests and browser checks; Lesson 9 admin-cancel lock test and security-event test | VERIFIED FOR LESSON SLICE | Deployed: Administrator created Categories and granted the Organizer role (2026-12-10, reported by the student). Admin pagination at 25/50 and an invalid page size were not separately exercised (see Lesson 8) |
| `NFR-REL-001`, `AC-008` | EF Core persistence, migration history | Lessons 6–8 browser changes persisted across requests and restarts of the Development app; 2026-12-11: Events created on 2026-12-10 still listed on the deployed `/Events` after the `CEMS CD` #1 redeploy (new revision) | VERIFIED FOR LESSON SLICE | |
| SRS §11, `NFR-SEC-005`, `AC-009` | `UseExceptionHandler("/Home/Error")`, `HomeController.Error` (HTTP 500, no-store), generic `Error.cshtml` | Lesson 9 automated fault test in the non-Development `Testing` host | PARTIAL | Manual Production-mode fault check (lesson procedure) NOT EXECUTED |
| `AC-010` | `tests/CampusEvents.Tests` | 95/95 passed 2026-12-09; 98/98 passed 2026-12-10 (3 new `ProductionAdminBootstrapTests`); passed again in CI on 2026-12-11 (`CEMS CI` #3, `CEMS CD` #1) | VERIFIED FOR LESSON SLICE | Includes capacity, eligibility and authorization-sensitive cases |
| `NFR-SEC-001` | Role and owner checks on every protected action | Lessons 4–8 direct-route HTTP tests | VERIFIED FOR LESSON SLICE | |
| `NFR-SEC-002` | ASP.NET Core Identity password hashing | Framework behavior; Lesson 4 tests | IMPLEMENTED—UNVERIFIED | No separate review recorded |
| `NFR-SEC-003` | `[ValidateAntiForgeryToken]` on state-changing POSTs | Missing-token tests: Lesson 6 (lifecycle), Lesson 7 (Register), Lesson 8 (admin cancel), Lesson 4 (logout) | PARTIAL | Category and role-change POSTs use the attribute; missing-token tests for them not added |
| `NFR-SEC-004` | User Secrets locally; Azure Container Apps secrets in production; no credentials in tracked files | Lesson 4 review; 2026-12-11 review of the 120 tracked files on `main`: no `bin/`, `obj/`, database files, `.env`, production settings or credentials; `appsettings.json` holds only logging and `AllowedHosts` | VERIFIED FOR LESSON SLICE | See OPS-SECRETS |
| `NFR-PER-001` | Public browse and Details | NOT EXECUTED | PARTIAL | Requires the 500-Event / 2,000-Registration dataset |
| `NFR-PER-002` | Database-composed filter, count and page query | Lesson 9 EF command log (see evidence context) | VERIFIED FOR LESSON SLICE | |
| `NFR-USA-001`–`NFR-USA-004` | Navigation, retained form values, confirmations, status/error messages | Lessons 5–8 browser observations | PARTIAL | Full actor task matrix not recorded |
| `NFR-ACC-001`–`NFR-ACC-003` | Labels, headings, keyboard-operable forms and paging | NOT EXECUTED | PARTIAL | Keyboard-only pass not recorded |
| `NFR-REL-002`, `NFR-REL-003` | Validation before mutation; transactional capacity | Lessons 5–7 rejected-write tests; Lesson 9 lock tests | VERIFIED FOR LESSON SLICE | |
| `NFR-COM-001`, `NFR-COM-002` | Responsive Razor pages and project CSS | NOT EXECUTED | PARTIAL | User decided a mobile-width check is not needed for this project (Lesson 5); two-browser check not recorded |
| `AC-011` | Combined quality checks above | Build, 98/98 tests, vulnerable-package listing and publish pass in CI on every pull request and on `main` | PARTIAL | Performance, keyboard-only and two-browser checks NOT EXECUTED (see the NFR rows) |
| `AC-012` | Release artifact and approved deployment | Lesson 10: deployed to Azure Container Apps (France Central) with Azure SQL free database; image from commit `89c8a17` built after the CI job passed; `/Events` loaded and Administrator sign-in worked on https://cems-ecotto.redcoast-4cef2f34.francecentral.azurecontainerapps.io. Remaining live checks in the Lesson 10 tables | VERIFIED FOR LESSON SLICE | Host: Azure Container Apps instead of App Service (App Service quota 0 in every allowed region; see Production-Readiness). 2026-12-11: automated release `CEMS CD` #1 from `main` passed CI, pushed the image and deployed it; smoke test of `/Events` passed |
| `AC-013` | Root `README.md`, `docs/Operations-SOP.md` | Updated in Lessons 9 and 10: clone, build, test, CI/CD and first-time deploy steps; live URL | VERIFIED FOR LESSON SLICE | The clone-build-test steps are the same ones the CI job runs on a clean runner. A from-scratch read-through by another person is not recorded |

## Lesson 10 evidence (2026-12-10)

| Date | Environment | Procedure | Observed outcome | Commit |
| --- | --- | --- | --- | --- |
| 2026-12-10 | Windows, SQL Server Express | `dotnet build`; `dotnet test -c Release` | Build succeeded; 98 total, 98 passed (95 inherited + 3 `ProductionAdminBootstrapTests`) | `lesson-10` before commit |
| 2026-12-10 | Azure SQL `cemsdb` (France Central, free offer) | `dotnet ef database update` with the server administrator | Ended with `Done.`; all migrations applied | `lesson-10` |
| 2026-12-10 | GitHub Actions | `CEMS Container Image` #1 (CI job + image job) | Passed in 9 m 2 s; image pushed to `ghcr.io/nightraccoon511/campus-events` | `89c8a17` |
| 2026-12-10 | Azure Container Apps `cems-ecotto` | GET `/Events` | Page "Events - CampusEvents", heading "Upcoming Campus Events", empty-state message (new database) | `89c8a17` |
| 2026-12-10 | Same | Sign in as the bootstrapped Administrator | Succeeded (second revision start; see Production-Readiness) | `89c8a17` |
| 2026-12-10 | Same | Bootstrap secrets removed, new revision | `/Events` still loads | `89c8a17` |

## Lesson 10 evidence: automated release (2026-12-11)

| Date | Environment | Procedure | Observed outcome | Commit |
| --- | --- | --- | --- | --- |
| 2026-12-11 | GitHub Actions | `CEMS CI` #3 on pull request #2 (`lesson-10` → `main`) | All checks passed in 11 m 50 s | `8d6a5ce` |
| 2026-12-11 | GitHub Actions + Azure (OIDC, user-assigned managed identity `id-cems-github-deploy`, Contributor on `cems-ecotto` only) | `CEMS CD` #1, triggered by the merge to `main` | Success in 11 m 29 s: `ci / build-test-package` 8 m 32 s (release ZIP SHA-256 `240D5AC11BC2F6E69DF7141B7C9E297A0CA7A5F10B0644ADDDA625C55596BC77`), `Build and push tested image` 34 s, `Deploy to Azure Container Apps` 2 m 14 s; deployed image `ghcr.io/nightraccoon511/campus-events:a778e77…`; `/Events` smoke test passed | `a778e77` |
| 2026-12-11 | Azure Container Apps `cems-ecotto` | GET `/Events` after the redeploy | Loads; Events created on 2026-12-10 (One Piece, Dooms Day, Estudio Junto, Job Fair) still listed | `a778e77` |

Deployment paths executed: manual portal provisioning + GitHub-built container image (Lesson 10), then automated CI → image → deploy on every push to `main` (`cems-cd.yml`). Not executed: App Service manual ZIP deploy, App Service OIDC deploy workflow, Bicep automated path, AI agent-assisted path.

### Live acceptance checklist (deployed URL)

| Scenario | Expected result | Observed evidence |
| --- | --- | --- |
| Public catalog and Details | HTTPS; eligible Events; preserved filters and paging | 2026-12-10, reported by the student: catalog over HTTPS shows the newly published Event. Filters and 10/25/50 paging with many Events: not recorded |
| Participant registration and cancellation | Correct eligibility, capacity and persistence | 2026-12-10, reported by the student: new Participant account registered for the Event and it appears in My Registrations. Cancellation and full-Event refusal: not recorded |
| Organizer management and foreign ownership | Authorized mutations; foreign access refused | 2026-12-10, reported by the student: Organizer created, published and edited an Event. Foreign-owner refusal: not recorded |
| Administrator and dual-role workflows | Approved distinct role contracts | 2026-12-10, reported by the student: Administrator created Categories and granted the Organizer role to a registered account. Dual-role roster exception: not recorded |
| Rejected mutation | No unauthorized or partial write | Pending |
| Normal redeploy/restart | Persisted records remain; session policy observed | 2026-12-11: Events created before the `CEMS CD` #1 redeploy are still listed afterwards. Session policy after a new revision not separately observed (Data Protection keys are not persisted, so users are expected to sign in again; see Production-Readiness) |
| Runtime SQL authority | Required DML works; schema authority absent | Runtime user holds only `db_datareader` / `db_datawriter`; reads and writes (accounts, Categories, Event, Registration) work through the app. Absence of schema rights: by role definition, not separately tested |
| Recovery rehearsal | Approved isolated restore or documented blocker | NOT EXECUTED |
