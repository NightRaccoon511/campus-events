# CEMS Lesson 6 — Working Traceability Evidence

Date: 2026-12-08
Branch: `lesson-06`
Application / test target: net10.0
Database environment: local Development SQL Server Express, CampusEventsDb; automated tests use isolated, fixture-owned SQL Server databases created from the existing migrations.
Schema: no new migration. Lifecycle commands change the existing `Event.Status` column.

Automated results: user reports `dotnet test -c Release` completed with 59 passed, 0 failed, 0 skipped. The Organizer test class now has 31 cases: the Lesson 5 cases (with `Edit_ForeignOrIneligibleEvent_DoesNotMutate` reduced to the `foreign` and `cancelled` cases, as the lesson specifies) plus 21 new lifecycle cases.

Test adaptation: in `Delete_ConfirmationGetIsSafe_AndPostDeletesDraft`, the lesson text expects HTTP 405 for a GET to the POST-only `DeleteConfirmed` action while its sample assertion expects 404. The test accepts either refusal status and still asserts that the Draft row is unchanged.

Manual observations (user report and screenshots, 2026-12-08), signed in as the classroom Organizer:
- Draft "Doomsday" (future start) was published from Manage; its status became Published and it appeared in the public `/Events` catalog (3 results).
- "Doomsday" was then cancelled from Manage; its status became Cancelled, only **View Details** remained, and it disappeared from the public catalog (2 results).
- `/Events/Details/{id}` for the Cancelled "Doomsday" opened and showed "This Event has been cancelled."
- Published past Event "Alumni Panel Archive" showed View Details and Edit, with no Cancel control; future Published Events showed Cancel Event.
- Saving an owned Published Event ("Library Research Night") through Edit redirected to Manage with "Success: Library Research Night was updated."

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-005`, `FR-EVT-007`, `BR-EVT-002` | `EventsController.Publish`, Manage POST form, injected clock | Browser: "Doomsday" published. Automated: valid Publish; Published, Cancelled, exact-start, past-start refusals with unchanged rows; foreign-owner 404 | VERIFIED FOR LESSON SLICE | Strict `StartDateTime > now` rule |
| `FR-EVT-008`, `BR-EVT-005`, `FR-SRH-001–002`, `FR-SRH-009` | Inherited Index query with search, Category, page, and page size | Browser: Published Event appeared, Cancelled Event disappeared. Automated: search + Category + page size 25 before Publish, after Publish, and after Cancel; inherited catalog tests pass | VERIFIED FOR LESSON SLICE | 10/25/50 page-size behavior retained |
| `FR-EVT-009`, `BR-EVT-006` | `EventsController.Cancel`, Manage POST form | Browser: "Doomsday" cancelled. Automated: Draft, Cancelled, exact-start, past-start refusals with unchanged rows; foreign-owner 404 | VERIFIED FOR LESSON SLICE | Cancellation keeps the row |
| `FR-EVT-010`, `FR-SRH-008`, `BR-EVT-007` | Details accepts Published or Cancelled; cancellation notice | Browser: Cancelled Details page with notice. Automated: Cancelled Details HTTP 200 with notice; republish refused; Draft and missing Details still 404 | VERIFIED FOR LESSON SLICE | Cancelled is terminal |
| `FR-EVT-011`, `BR-EVT-008` | Delete confirmation GET; guarded `DeleteConfirmed` POST | Automated: confirmation GET does not write; GET to `DeleteConfirmed` refused; POST deletes owned Draft; Published, Cancelled, foreign refused | PARTIAL | Zero-current-Registration check requires the Registration model (Lesson 7). Delete was not exercised in the browser |
| `FR-EVT-004`, `FR-EVT-006`, `BR-EVT-009–010` | Edit GET/POST for owned Draft and Published; Cancelled refused | Browser: Published Edit saved with success message. Automated: Published Edit keeps owner, status, `CreatedAt`; invalid Category leaves row unchanged; Cancelled GET/POST redirected without change | PARTIAL | Published capacity floor requires current Registration counts (Lesson 7) |
| `FR-EVT-005`, `FR-ACC-006`, `BR-AUT-001–002`, `BR-AUT-004` | Owned Manage and per-action role and ownership checks | Automated: anonymous redirected to Login, Participant to AccessDenied, foreign IDs 404 | PARTIAL | Organizer endpoints covered; Participant and Administrator workflows come later |
| `NFR-SEC-001`, `NFR-SEC-003` | Role and owner guards; antiforgery on every lifecycle POST | Automated: POST without token returns 400 for Publish, Cancel, DeleteConfirmed, and Edit; no row change | VERIFIED FOR LESSON SLICE | |
| `NFR-USA-003–004`, `NFR-ACC-001–003` | Delete confirmation view; status and error messages; button styles | Browser: success message and Cancelled notice observed | PARTIAL | Keyboard-only, screen-reader, and narrow-viewport checks not recorded |
| `NFR-REL-001–002`, `AC-003`, `AC-005`, `AC-009–010` | Guarded mutations and cumulative test suite | 59/59 tests passed; rejected requests compared against row snapshots | PARTIAL | Registration and capacity coverage arrives in Lesson 7; concurrent lifecycle protection is planned for Lesson 9 |

Commit reference: included in the `lesson-06` branch commit containing this record.
