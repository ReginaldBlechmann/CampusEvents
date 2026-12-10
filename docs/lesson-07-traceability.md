# CEMS Lesson 7 — Working Traceability Evidence

Date: 2026-12-10
Branch / commit: lesson-07
Application / test target: net11.0
Database environment: Isolated per-test SQL Server databases (`localhost\SQLEXPRESS`) and local Development database with `AddParticipantRegistrations` migration applied
Automated results: 70 executed / 70 passed / 0 failed / 0 skipped
Manual observations: Verified live registration counts on `/Events/Details/{id}`, Participant `Register` POST, duplicate & full refusal messages, `/Registrations/Mine` owner-scoped view and `Cancel` POST releasing capacity, Draft deletion refusal when Registrations exist, and Published Capacity Edit floor.

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-003`; `FR-REG-001`–`FR-REG-005`; `BR-REG-001`–`BR-REG-004` | `Registration`, `RegistrationService`, protected Register POST, SQL Server indexes/transaction | Relational outcomes (`DraftEvent_IsUnavailable`, `CancelledEvent_IsUnavailable`, `SameUser_CannotRegisterTwice`, `CompetingRequests_ForLastSeat_OnlyOnePersists`), HTTP POSTs, SQL rows | `VERIFIED FOR LESSON SLICE` | Composite `(UserId, EventId)` unique index + `UPDLOCK, HOLDLOCK` Event row coordination |
| `UC-004`; `FR-REG-006`–`FR-REG-008`; `BR-REG-005`–`BR-REG-006` | `RegistrationsController.Mine`, owner-scoped `Cancel`, derived counts | `OwnCancellation_DoesNotDeleteAnotherUsersRegistration`, browser/SQL checks | `VERIFIED FOR LESSON SLICE` | Cancellation removes row and releases capacity |
| `FR-SRH-004`; `FR-SRH-008` | `EventDetailsViewModel` and persisted counts; retained Cancelled visibility | `Details_PublishedEvent_ProvidesCurrentAvailabilityModel` and HTTP Details tests | `VERIFIED FOR LESSON SLICE` | Public catalog predicates and 10/25/50 paging preserved |
| `FR-EVT-011`; `BR-EVT-008` | Transactional Draft Delete POST and Registration existence check | `DraftDelete_WithRegistration_IsRefused` and unregistered Draft deletion tests | `VERIFIED FOR LESSON SLICE` | Enforces ownership, Draft status, and zero current Registrations |
| `FR-EVT-004`; `FR-EVT-006`; `BR-EVT-009` | Owned Edit transaction and current Registration count floor | `PublishedCapacity_BelowCurrentCount_IsRejected`, `RegisterAndCapacityEdit_OrderedWritesPreserveInvariant`, `RegisterAndCapacityEdit_CompetingPostsPreserveInvariant` | `VERIFIED FOR LESSON SLICE` | Shares Event-row locking discipline with `RegistrationService` |
| `NFR-REL-001`–`NFR-REL-003`; `AC-005`; `AC-009` | SQL Server persistence, constraints, coordinated writers, controlled rejections | Relational and contention test suite | `PARTIAL` | Cancel vs Edit start-time coordination and Admin lifecycle locks extend in Lesson 9 |
| `AC-004` | Participant Register, Mine, Cancel | End-to-end HTTP and browser/database scenarios | `VERIFIED FOR LESSON SLICE` | Full Participant workflow verified |
| `AC-010` | Cumulative test suite plus added registration tests | 70 test cases executed and passed | `PARTIAL` | Administrator endpoints and tests follow in Lesson 8 |
| `FR-ACC-006` | Participant/Organizer authorization retained | Prior tests plus new role/ownership scenarios | `PARTIAL` | Full acceptance includes Administrator scope in Lesson 8 |
