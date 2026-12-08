# CEMS Lesson 3 — Working Traceability Evidence

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| FR-SRH-005–006 | `EventsController.Index`; GET form in `Views/Events/Index.cshtml` | Controller regression cases are included; user reported the full test command completed successfully | VERIFIED FOR LESSON SLICE | Search covers title or location; Category filter intersects with search |
| FR-SRH-007 | Empty-results branch in `Views/Events/Index.cshtml` | Controller test verifies zero matching Events and zero pages | VERIFIED FOR LESSON SLICE | Browser HTTP status for this specific case was not recorded |
| FR-SRH-009 / SRS §11 | `EventsController.Index`; `EventSearchViewModel`; pagination links in Index View | Tests cover allowed page sizes, boundaries, malformed/invalid inputs, deterministic order; user reported the full suite succeeded | VERIFIED FOR LESSON SLICE | Final test count/output was not captured in this record |
| NFR-PER-002 | Filtered count and ordered `Skip`/`Take` query | Release application build succeeded with zero warnings and zero errors; controller tests cover bounded results | VERIFIED FOR LESSON SLICE | No separate performance benchmark was run |
| NFR-ACC-001–003 / NFR-COM-002 | Labeled GET controls, status text, navigation landmarks, responsive rules in `wwwroot/css/site.css` | User confirmed the updated Events page and controls work | PARTIAL | A keyboard-only and narrow-viewport audit was not recorded |
| Invalid page size behavior | `ErrorPageViewModel`; `Views/Shared/BadRequest.cshtml` | HTTP tests cover malformed and unsupported values; user reported successful `dotnet test -c Release` after configuring SQL Server Express | VERIFIED FOR LESSON SLICE | Exact final test summary was not captured |
| AC-001 / AC-010 | Catalog behavior and automated regression suite | User reports successful test run and browser verification; Release application build passed | VERIFIED FOR LESSON SLICE | No commit existed when this record was prepared; this record is included in the Lesson 3 commit |

**Environment:** Windows; project root `C:\Users\eliud\CampusEvents`; SQL Server Express at `localhost\SQLEXPRESS`; test connection targets `master` and creates isolated test databases. The user configured `CEMS_TEST_SQLSERVER` in the test terminal because LocalDB was unavailable.

**Verification record:** `dotnet restore` completed successfully. `dotnet build src\CampusEvents\CampusEvents.csproj -c Release --no-restore` succeeded with zero warnings and zero errors. The user subsequently reported that `dotnet test -c Release` completed successfully after the missing HTTP context was added to the inherited controller test. The user also confirmed that the updated Events page works in the browser. The final test summary and detailed browser scenario URLs were not captured.

**Commit reference:** Included in the `lesson-03` branch commit containing this record.
