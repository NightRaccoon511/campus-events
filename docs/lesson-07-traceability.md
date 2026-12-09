# CEMS Lesson 7 — Working Traceability Evidence

Date: 2026-12-09
Branch: `lesson-07`
Application / test target: net10.0
Database environment: local Development SQL Server Express, CampusEventsDb; automated tests use isolated, fixture-owned SQL Server databases created from the migrations.

Schema: new migration `AddParticipantRegistrations`, inspected before use. `Up()` only creates the `Registrations` table (`Id`, `UserId`, `EventId`, `CreatedAt`), restrict foreign keys to `AspNetUsers` and `Events`, an `EventId` index, and a unique `(UserId, EventId)` index. `Down()` drops only that table. No existing table, column, or constraint is changed. The migration was applied to the Development database; the browser checks below ran against it.

Automated results: user reports `dotnet test -c Release` completed with 72 passed, 0 failed, 0 skipped (59 inherited cases plus 13 new: 3 `RegistrationServiceTests`, 1 Details view-model test in `EventsControllerTests`, and 9 HTTP cases in `OrganizerEventHttpTests`).

Adaptations from the lesson text:
- `Views/Participant/Index.cshtml` uses the lesson's new content and keeps the Lesson 4 "Signed in as" line.
- The new Details test in `EventsControllerTests.cs` builds the controller directly, the same way as the file's existing tests, because the lesson's `CreateController` helper does not exist in this project. Its assertions are unchanged.
- The optional exercise test `CancelledEvent_IsUnavailable` was not added.

Manual observations (user screenshots, 2026-12-09), signed in as a Participant account:
- Details for "Library Research Night" (Published, future, Capacity 60) showed Current registrations 0, Remaining capacity 60, and a Register button.
- Register showed "Success: Registration confirmed.", Current registrations 1, Remaining capacity 59, and "You already have a current Registration for this Event."
- My Registrations listed the Event with View Event and Cancel My Registration.
- Cancel My Registration showed "Success: Your Registration was cancelled and the place is available again." and an empty list.
- Details then showed Current registrations 0, Remaining capacity 60, and the Register button again.

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-003`; `FR-REG-001`–`FR-REG-005`; `BR-REG-001`–`BR-REG-004` | `Registration`, `RegistrationService`, protected Register POST, unique index, Event-row transaction | Browser: successful registration and confirmation. Automated: Draft unavailable, duplicate refused with one row, competing last-seat requests leave one row, valid HTTP Register, Draft POST refused, anonymous and tokenless POST refused | VERIFIED FOR LESSON SLICE | Cancelled-Event Register test (optional exercise) not added |
| `UC-004`; `FR-REG-006`–`FR-REG-008`; `BR-REG-005`–`BR-REG-006` | `RegistrationsController.Mine` and `Cancel`, derived counts | Browser: own registration listed and cancelled; place released. Automated: foreign Registration ID returns 404 and row remains; own cancellation removes only own row | VERIFIED FOR LESSON SLICE | Exact-start cancellation refusal not separately tested |
| `FR-SRH-004`; `FR-SRH-008` | `EventDetailsViewModel`; Details view with current and remaining places; Published/Cancelled visibility kept | Browser: counts changed 0/60 → 1/59 → 0/60. Automated: Details view model with 1 current and 1 remaining; Draft/missing still 404; Lesson 6 Cancelled Details test passes | VERIFIED FOR LESSON SLICE | |
| `FR-EVT-011`; `BR-EVT-008` | Transactional `DeleteConfirmed` with Registration existence check | Automated: Draft with a Registration is not deleted; refusal message shown; both rows remain | VERIFIED FOR LESSON SLICE | Not exercised in the browser |
| `FR-EVT-004`; `FR-EVT-006`; `BR-EVT-009` | Locked Edit POST with current Registration floor | Automated: Capacity below count rejected with field error and unchanged row; ordered Register/Edit (both orders) and competing Register/Edit end with count ≤ Capacity | VERIFIED FOR LESSON SLICE | Not exercised in the browser |
| `NFR-REL-001`–`NFR-REL-003`; `AC-005`; `AC-009` | SQL Server constraints, Event-row lock, controlled refusals | Automated competing-request tests and fresh-context row checks | PARTIAL | Two-session SQL lock observation not performed; Registration Cancel vs. Edit start-time race is planned for Lesson 9 |
| `AC-004` | Participant Register, Mine, Cancel | Browser end-to-end flow above | VERIFIED FOR LESSON SLICE | Duplicate and full-Event cases verified by automated tests only |
| `AC-010` | Cumulative test suite | 72/72 passed | PARTIAL | Administrator scope comes in later lessons |
| `FR-ACC-006` | Participant and Organizer authorization | Automated role, ownership, and antiforgery tests | PARTIAL | Administrator scope pending |

Commit reference: included in the `lesson-07` branch commit containing this record.
