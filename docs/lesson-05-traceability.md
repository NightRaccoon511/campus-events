# CEMS Lesson 5 — Working Traceability Evidence

Date: 2026-12-08
Branch: `lesson-05`
Application / test target: net10.0
Database environment: local Development SQL Server Express, CampusEventsDb; automated tests use isolated, fixture-owned SQL Server databases created from the existing migrations.
Schema: no new migration. `EventInputModel` is a request model, not an EF Core entity.

Automated results: user reports `dotnet test -c Release` completed with 39 passed, 0 failed, 0 skipped (28 inherited cases plus 11 new Organizer cases in `OrganizerEventHttpTests.cs`).

Manual observations (user report and screenshot, 2026-12-08): signed in as the classroom Organizer; the **Organizer Events** link appeared in the shared navigation; `/Events/Manage` listed the Organizer's own Published and Draft Events, with **Edit** shown only on Draft Events. A new Event ("Doomsday") was created through the Create form and appeared in the list with status Draft. On the owned Draft Edit form, an End date/time earlier than the Start date/time was rejected with the chronology message, the other entered values remained in the form, and the Event was unchanged after Cancel.

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-005`, `FR-EVT-001–003` | `EventsController.Create` (GET/POST), `EventInputModel`, `Views/Events/Create.cshtml` | Browser: Organizer created "Doomsday", listed as Draft. Automated R2: forged `OrganizerId`/`Status`/`CreatedAt` ignored; owner, Draft status, and clock-based `CreatedAt` assigned by the server; PRG redirect to Manage | PARTIAL | Draft creation and server-assigned ownership verified; remaining UC-005 lifecycle behavior (publish, cancel, delete) is outside this lesson |
| `FR-EVT-005`, `BR-AUT-002` | `EventsController.Manage`, `Views/Events/Manage.cshtml` | Browser: Organizer saw own Events across statuses. Automated R1: anonymous redirected to Login, Participant redirected to AccessDenied, foreign Organizer's Event not listed | VERIFIED FOR LESSON SLICE | Role-protected, owner-scoped query |
| `FR-EVT-004`, `BR-EVT-001`, `BR-EVT-003–004` | `EventInputModel` validation, `ValidateCategoryAsync`, Create/Edit POST | Browser: Edit with End before Start rejected with message; values retained; Event unchanged. Automated R3 (5 cases): missing Title, whitespace Title, invalid chronology, zero Capacity, unknown Category; no row inserted | VERIFIED FOR LESSON SLICE | Database check constraints and Category foreign key remain as a second layer |
| `FR-EVT-006`, `BR-AUT-004` | `EventsController.Edit` (GET/POST) with owner + Draft predicate | Automated R4 (3 cases): foreign Draft, owned Published, owned Cancelled return 404 on GET and POST with stored rows unchanged. Automated R5: valid owned Draft edit persists only editable fields; owner, status, and `CreatedAt` unchanged; invalid edit leaves row unchanged | PARTIAL | Owned-Draft Edit verified; wider FR-EVT-006 lifecycle scope remains for later lessons |
| `NFR-SEC-003`, `NFR-REL-001–002` | `[ValidateAntiForgeryToken]` on Create/Edit POST; validation before mutation and save | Automated R2–R5 use real antiforgery tokens and compare database state before/after rejected requests | IMPLEMENTED—PARTIALLY VERIFIED | A tokenless Create/Edit POST was not separately tested in this lesson |
| `NFR-USA-002`, `NFR-ACC-001–003`, `NFR-COM-002` | Manage/Create/Edit views; Lesson 5 rules in `wwwroot/css/site.css` | Browser: labeled forms, visible validation message, retained values, desktop layout observed | PARTIAL | Keyboard-only and narrow-viewport audit not recorded |
| `FR-SRH-009`, `FR-ACC-001–007`, `AC-010` | Inherited catalog, Identity, and cumulative test suite | All 28 inherited tests still pass within the 39-test run | VERIFIED FOR LESSON SLICE | Public catalog and account behavior retained |

Test adaptation: `EventsControllerTests.cs` and `Lesson03CatalogTests.cs` now pass `null!` for the new `UserManager<ApplicationUser>` constructor argument. Those tests call only the public `Index` and `Details` actions, which do not use it; their assertions are unchanged.

Commit reference: included in the `lesson-05` branch commit containing this record.
