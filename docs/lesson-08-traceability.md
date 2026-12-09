# CEMS Lesson 8 — Working Traceability Evidence

Date: 2026-12-09
Branch: `lesson-08`
Application / test target: net10.0
Database environment: local Development SQL Server Express, CampusEventsDb; automated tests use isolated, fixture-owned SQL Server databases created from the migrations.

Schema: no new migration. The lesson's `EnforceCategoryNameUniqueness` migration was not needed: since `InitialCemsCatalog`, `Categories.Name` has been `nvarchar(100)`, non-null, with case-insensitive collation `Latin1_General_100_CI_AS` and the unique index `IX_Categories_Name`. The lesson specifies `SQL_Latin1_General_CP1_CI_AS`; both collations are case-insensitive and accent-sensitive, so the existing schema meets `BR-CAT-001`. `ApplicationDbContext.CategoryNameCollation` holds the existing collation name. `dotnet ef migrations has-pending-model-changes` reported "No changes have been made to the model since the last migration."

Automated results: user reports `dotnet test -c Release` completed with 87 passed, 0 failed, 0 skipped (72 inherited cases plus 15 new cases in `OrganizerEventHttpTests.cs`: 7 facts and 8 theory cases).

Not included: the lesson mentions two further tests (`RegistrationLinks_ReflectIndependentRolesAndOwnerScope` and the Administrator Event pagination tests) "supplied with the updated Lesson 8 codebase". Their source is not in the lesson document, so they were not added. Administrator pagination at 25/50, the invalid page-size response, and the 57-Event dataset were not exercised.

Manual observations (user screenshots, 2026-12-09):
- Organizer: Manage shows View Registrations on Published and Cancelled Events; the Registrations page for "Alumni Panel Archive" shows Capacity 100, Current registrations 0, Remaining capacity 100, and the empty-state message.
- Administrator (admin@campus.local): the Administration link appears; the dashboard shows Event Oversight, Organizer Access, and Categories.
- Event Oversight lists all 6 Events with Organizer, Category, Status, Location, and Start; "Showing 1–6 of 6 Events"; Cancel Event appears only on future Published Events (for example, Library Research Night) and not on the Cancelled or past Published Events.
- Organizer Access lists 3 existing accounts with their Organizer status and the matching Grant or Remove control.
- Category Management lists Academic, Career, and Social with Edit and Delete; creating "academic" returned "A Category with this name already exists."

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-006`, `FR-REG-009`, `FR-REG-010` | `EventsController.Registrations`, `OrganizerRegistrationViewModel`, `Registrations.cshtml`, Manage link | Browser: owned Event Registrations page. Automated: owner 200, foreign Event 404 without participant data, Participant Access Denied, dual-role foreign Event 200 with participant email | VERIFIED FOR LESSON SLICE | Dual-role exception verified by automated test only |
| `FR-ADM-001`, `BR-AUT-003`, `BR-AUT-004` | `AdminController`, `AdminUsersController`, `AdminCategoriesController` with class-level Administrator authorization | Automated: Participant receives Access Denied on `/Admin`, `/Admin/Events`, `/AdminUsers`, `/AdminCategories`. Browser: Administration visible to admin | VERIFIED FOR LESSON SLICE | |
| `FR-ADM-002`, `UC-007` | `GrantOrganizer` / `RemoveOrganizer` | Browser: account list with Organizer status. Automated: grant gives Manage access in a new session; removal returns Access Denied in a new session; display name, email, Administrator role, and Event owner unchanged | VERIFIED FOR LESSON SLICE | Grant/remove not clicked in the browser |
| `FR-ADM-003`, `UC-008` | `AdminController.Events`, `AdminEventsViewModel`, `Admin/Events.cshtml` | Browser: all 6 Events across statuses, page size 10 | PARTIAL | Pagination at 25/50, invalid page size 400, and multi-page navigation not exercised |
| `FR-ADM-004`, `FR-EVT-010`, `UC-008` | `AdminController.CancelEvent` with `TimeProvider` | Automated: cross-owner future Published cancelled with `OrganizerId` kept; missing token 400 with no change; Draft, Cancelled, exact-start, past-start refused with alert and no change | VERIFIED FOR LESSON SLICE | Cancel not clicked in the browser; Event-row locking deferred to Lesson 9 |
| `FR-ADM-005`, `FR-ADM-006`, `BR-CAT-001` | Category Create/Edit, application pre-check, existing case-insensitive unique index | Browser: "academic" refused. Automated: case-variant Create and Edit refused, own-name Edit accepted; direct database insert of "design" after "Design" rejected by `IX_Categories_Name` | VERIFIED FOR LESSON SLICE | Existing collation kept (see Schema) |
| `FR-ADM-007`, `BR-CAT-002` | Delete confirmation GET, guarded `DeleteConfirmed` POST, Restrict foreign key | Automated: referenced Category refused with message, Category and Event kept; unused Category deleted | VERIFIED FOR LESSON SLICE | Not exercised in the browser |
| `FR-ACC-006`, `AC-006`, `AC-007` | Participant, Organizer, and Administrator protections | Cumulative authorization tests | PARTIAL | Project-wide reconciliation is Lesson 9 work |
| `AC-005`, `AC-009`, `AC-010` | Database constraints, controlled refusals, cumulative suite | 87/87 passed | PARTIAL | Two lesson-referenced tests not available (see above) |

Other changes: `Views/Home/Privacy.cshtml` uses the lesson's classroom-application notice; the layout shows Administration only to Administrators; `site.css` adds `.management-list` and `.management-card`.

Commit reference: included in the `lesson-08` branch commit containing this record.
