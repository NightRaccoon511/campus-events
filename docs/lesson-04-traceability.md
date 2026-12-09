# CEMS Lesson 4 — Working Traceability Evidence

Date: 2026-12-08
Branch / commit: `lesson-04` / `Lesson 04: Implemented and Verified`
Application / test target: net10.0
Database environment: local Development SQL Server Express, CampusEventsDb
Automated results: user reports `dotnet test -c Release` from the VS Code terminal completed with 28 passed tests. The Release build of `tests/CampusEvents.Tests/CampusEvents.Tests.csproj` also passed with 0 warnings and 0 errors. An earlier attempt from a different terminal session could not locate `localhost\SQLEXPRESS` (SQL Network Interfaces error 26); rerunning from the user's VS Code terminal succeeded.
Manual observations (user report and screenshots, 2026-12-08): migration completed; backup was created and `RESTORE VERIFYONLY` reported a valid backup. A read-only post-migration query found Organizer `seed-organizer-001` and five Events still referencing it; current counts were 1 user, 5 Events, and 3 Categories at that time. User confirmed successful login with both seeded accounts, correct `Organizer` and `Administrator` navigation badges, Events catalog visible while signed in, and Logout working. The Administrator also reached `/Participant`. Exact pre-upgrade row counts were not recorded.

| SRS reference | Implementation | Check | Result |
| --- | --- | --- | --- |
| UC-002, FR-ACC-001–002 | Registration action and Identity store | Registration and duplicate email | Covered by the automated test suite; user reports all 28 tests passed |
| FR-ACC-003–004 | Login and SignInManager | Valid and invalid credentials | User manually confirmed successful login for both seeded accounts; automated suite passed |
| FR-ACC-005, NFR-SEC-003 | Antiforgery-protected Logout POST | Logout and CSRF protection | User manually confirmed Logout works; automated suite passed |
| FR-ACC-006, BR-AUT-001, BR-AUT-004 | Protected Participant page and role endpoint | Anonymous and role access | Administrator manually reached `/Participant`; automated suite passed |
| FR-ACC-007 | Local return URL validation | Local and external return URL | Covered by the automated test suite; user reports all 28 tests passed |
| NFR-SEC-001–002 | Identity configuration and roles | Migration and protected access | Migration generated and inspected; user reports database update succeeded; post-update check confirms the Organizer and five Event references remain. User screenshots show the expected Organizer and Administrator role badges. A pre-upgrade count comparison was not recorded. |
| NFR-SEC-004–005 | User Secrets and generic login errors | Source review and UI errors | Source review complete; successful seeded-account logins observed; automated suite passed |
| AC-002, AC-010 | Authentication and catalog regression suites | HTTP, database, and browser checks | User reports 28 tests passed in Release from VS Code; user also confirmed login, role badges, catalog visibility, and logout manually |

Migration inspection: `AddIdentityAuthentication` adds Identity fields to the existing `AspNetUsers` table and creates the Identity role, claim, login, token, and membership tables. Its `Up` method does not drop or replace `AspNetUsers`, `Events`, or `Categories`. The user ran the read-only check in `docs/lesson-04-post-migration-check.sql`; it confirms the migration is recorded as applied, `seed-organizer-001` remains, five Events still reference that organizer, and current table counts are 1 user, 5 Events, and 3 Categories. Exact pre/post row-count comparison remains unavailable because no pre-upgrade baseline was captured.

Test execution detail: the first attempt, from a different terminal session, used `CEMS_TEST_SQLSERVER=Server=localhost\SQLEXPRESS;Database=master;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=5`; that session could not discover the instance. The user then ran `dotnet test -c Release` from VS Code and reported 28 successful tests. The suite's isolated database cleanup is handled by its test fixture; cleanup was not independently inspected after the user's run.
