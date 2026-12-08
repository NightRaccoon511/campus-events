# CEMS implementation and verification record

## Lesson 1 — MVC vertical slice

| Requirement / reference | Implementation | Verification evidence | Status |
| --- | --- | --- | --- |
| SRS §§3.1–3.2: ASP.NET Core MVC, Razor, server-rendered pages, project-owned HTML/CSS, Git, automated verification | MVC application, shared layout, project CSS, and test project | Lesson 1 build and controller test were reported passing before this Lesson 2 branch; published on `lesson-01` | Implemented |
| SRS §9.2: browser request returns server-rendered HTML | `GET /Events` → `EventsController.Index()` → `Views/Events/Index.cshtml` | Browser Network response and manual page inspection not recorded | Implemented; manual check pending |
| Lesson 1 title contract | Controller supplies and View renders `Student Research Showcase` | Superseded by the persisted catalog in Lesson 2 | Superseded |
| Navigation and responsive styling | Shared layout links Home, Events, Privacy; project CSS provides focus and narrow-width wrapping | Manual keyboard, navigation, and narrow viewport checks not recorded | Implemented; manual check pending |

## Lesson 2 — relational data and public event catalog

| Requirement / reference | Implementation | Verification evidence | Status |
| --- | --- | --- | --- |
| SRS §§3.1–3.2, 4.1, 8.1–8.3: MVC, relational persistence, required Event fields, relationships, durable integrity | SQL Server EF Core entities and context; required fields, foreign keys, restrictive deletes, capacity and schedule checks; case-insensitive unique Category name | Migration applied in the user's SQLEXPRESS database; catalog loaded successfully; full solution build passed | Implemented and verified |
| Database versioning | `src/CampusEvents/Migrations/*_InitialCemsCatalog.cs`; solution-local EF CLI manifest | Migration generated with EF Core 10.0.13 and applied successfully by the user | Implemented and verified |
| UC-001, FR-SRH-001, BR-EVT-005: public catalog only lists Published upcoming events | `EventsController.Index()` filters by Published status and future start; SQL query loads Category and orders by start then Id | Catalog visible in browser; all 5 automated SQL Server tests passed | Implemented and verified |
| FR-SRH-002: deterministic chronological ordering | Query orders by `StartDateTime`, then unique `Id` | Covered by the catalog test; all 5 tests passed | Implemented and verified |
| FR-SRH-003–004: published event Details and required fields | Details query loads Category and Organizer and renders description, location, times, and capacity | User confirmed both seeded Details pages render and Back to Events works; automated tests passed | Implemented and verified |
| BR-EVT-001, BR-EVT-003, BR-EVT-004: valid schedule, positive capacity, valid category reference | SQL check constraints and Category foreign key | Migration inspected and applied | Implemented and verified |
| BR-CAT-001–002: case-insensitive Category uniqueness; protect referenced categories | Case-insensitive SQL collation, unique index, and restrictive foreign key delete behavior | Migration inspected and applied | Implemented and verified |
| Development seed data | `DbInitializer.SeedAsync` inserts a fixed organizer, three categories, and five sample events without overwriting partial or unrelated data | Empty/partial/idempotent tests passed; the two upcoming sample events appeared in the browser | Implemented and verified |
| FR-SRH-008: directly view previously published Cancelled events | Lesson 2 marks this behavior as deferred; Details intentionally returns 404 for non-Published events | Deferred in this lesson | Deferred |
| AC-001, AC-005, AC-008–011, AC-013: workflow, integrity, persistence, failure handling, tests, quality, setup | Database-backed catalog, controlled 404, isolated test database fixture, setup documentation | User's test run: 5 passed, 0 failed; browser catalog, Details, and return navigation confirmed | Core lesson workflow verified; extra manual checks remain |

### Pending verification steps

1. In the browser, manually inspect missing and Draft Details responses, keyboard focus, and a narrow viewport.
2. Optionally inspect the applied tables and constraints with a SQL Server database tool.
3. Record the date and outcomes after those additional checks are performed.

## Lesson 3 — search, filtering, pagination, and view-specific models

| Requirement / reference | Implementation | Verification evidence | Status |
| --- | --- | --- | --- |
| FR-SRH-005–006: search by title/location and filter by Category | `EventsController.Index` composes optional predicates on the Published/upcoming query; `EventSearchViewModel` returns filters and category choices | User-reported successful full test run; details in Lesson 3 evidence | Verified for Lesson 3; detailed browser cases not recorded |
| Bounded and deterministic retrieval | Matching count runs before ordered `Skip`/`Take`; page sizes are limited to 10, 25, and 50; invalid page numbers normalize | User-reported successful full test run; details in Lesson 3 evidence | Verified for Lesson 3 |
| Search/filter/page state and accessible interface | GET form, selected Category/page size, result range, empty state, and First/Previous/Next/Last links preserve the request state | User confirmed the updated Events page and controls work | Verified in browser at feature level; keyboard and narrow-width audit not recorded |
| Invalid explicit page size | Shared `ErrorPageViewModel` and `BadRequest.cshtml` render an explanatory HTTP 400 with a safe catalog return link | User-reported successful full test run, including the HTTP test cases | Verified for Lesson 3; exact test summary not captured |
| Regression coverage | Controller tests cover filtering, valid/invalid sizes, page normalization, empty results; HTTP tests cover model binding and rendered error response | User reported `dotnet test -c Release` completed successfully after configuring SQL Server Express | Verified by user report; exact test counts not recorded |

See [Lesson 3 traceability evidence](lesson-03-traceability.md) for the updated verification record.
