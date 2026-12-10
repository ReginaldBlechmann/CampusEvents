# Project 1 — CEMS traceability and acceptance evidence

## Requirement status legend

- PLANNED: requirement-related implementation is scheduled.
- DEFERRED: requirement-related work has an explicit approved deferral.
- PARTIAL: only part of the required scope is complete or supported by observed results.
- IMPLEMENTED—UNVERIFIED: implementation exists; the relevant observed check is outstanding.
- VERIFIED FOR LESSON SLICE: a bounded behavior has been observed successfully.
- FAILED: an executed check did not meet its expected result.

## Requirement and acceptance records

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-001`, `FR-SRH-001`–`FR-SRH-009`, `AC-001` | `EventsController`, `EventSearchViewModel`, `Index.cshtml`, `Details.cshtml` | Inherited catalog tests in `tests/CampusEvents.Tests/`; final filter, 10/25/50, boundary and live checks pending | PARTIAL | Database-side filter, sort, and `Skip`/`Take` paging implemented. |
| `UC-002`, `FR-ACC-001`–`FR-ACC-007`, `AC-002` | `AccountController`, `Program.cs` Identity & rate limiter (`account-post`) | Inherited auth HTTP tests; Lesson 9 rate-limiter and lockout tests added | PARTIAL | Generic invalid-login feedback and local return URL check retained. |
| `UC-005`, `FR-EVT-001`–`FR-EVT-011`, `BR-EVT-001`–`BR-EVT-010`, `AC-003` | `EventsController`, `EventWriteLock` (`UPDLOCK, HOLDLOCK`) | Inherited lifecycle/HTTP tests + Lesson 9 cross-workflow interleaving tests | PARTIAL | Publish, Organizer Cancel, Edit, and Draft Delete coordinated on Event lock; Lesson 10 live smoke pending. |
| `UC-003`, `UC-004`, `FR-REG-001`–`FR-REG-008`, `AC-004` | `RegistrationService`, `RegistrationsController` | Inherited service/HTTP tests + Lesson 9 transactional cancellation tests | PARTIAL | Registration Cancel acquires `EventWriteLock` before verifying time and ownership. |
| `BR-REG-002`–`BR-REG-004`, `BR-EVT-009`, `BR-CAT-001`–`BR-CAT-002`, `AC-005` | SQL Server unique/FK constraints, `EventWriteLock` transactions | Inherited relational tests; final run pending | PARTIAL | Final-seat and Category uniqueness/deletion guards in place. |
| `UC-006`, `FR-REG-009`, `FR-REG-010`, `AC-006` | `EventsController.Registrations`, `EventRegistrationsViewModel` | Owner/foreign/dual-role HTTP tests; Lesson 9 negative-disclosure checks | PARTIAL | Enforces `Organizer AND (owner OR Administrator)` and logs denied foreign roster attempts. |
| `UC-007`, `UC-008`, `FR-ADM-001`–`FR-ADM-007`, `AC-007` | `AdminController`, `AdminUsersController`, `AdminCategoriesController` | Inherited admin tests + Lesson 9 transactional `CancelEvent` & security-event checks | PARTIAL | Original `OrganizerId` preserved; role changes update `AspNetUserRoles`. |
| `NFR-REL-001`, `AC-008` | EF Core SQL Server persistence & migrations | Refresh/restart persistence checks; Lesson 10 live deployment pending | PARTIAL | Atomic transactions and migrations govern schema/data state. |
| SRS §11, `NFR-SEC-005`, `AC-009` | `HomeController.Error` (HTTP 500), `Views/Shared/Error.cshtml`, `Program.cs` | Lesson 9 non-Development 500 & redaction tests added; manual check pending | PARTIAL | Separates expected refusals from unhandled non-Development exceptions. |
| `AC-010` | `tests/CampusEvents.Tests/` cumulative xUnit suite | Run `dotnet test tests\CampusEvents.Tests\CampusEvents.Tests.csproj` to record actual counts | IMPLEMENTED—UNVERIFIED | Covers pagination, auth, registration capacity, organizer/admin workflows, and Lesson 9 hardening. |
| `NFR-SEC-001` | `[Authorize]`, role checks, ownership filters | Direct HTTP and browser role/owner tests | IMPLEMENTED—UNVERIFIED | Server-side enforcement independent of UI navigation visibility. |
| `NFR-SEC-002` | ASP.NET Core Identity password hashing | Identity configuration & login tests | IMPLEMENTED—UNVERIFIED | Passwords hashed via Identity (`PasswordSignInAsync`). |
| `NFR-SEC-003` | `[ValidateAntiForgeryToken]` & Razor form helpers | Missing-token HTTP tests & form audit | IMPLEMENTED—UNVERIFIED | Applied across state-changing POST actions. |
| `NFR-SEC-004` | User secrets, `appsettings.Development.json`, host config | Repository and secret review pending | PARTIAL | No secrets or production connection strings committed to source control. |
| `NFR-PER-001` | Normal browse and `Details` endpoints | Single-user timing up to 500 Events / 2,000 Registrations pending | PARTIAL | Target: ~2 seconds under approved single-user test conditions. |
| `NFR-PER-002` | Database-composed filtered/paged public query | Query composition & pagination tests | IMPLEMENTED—UNVERIFIED | Page sizes 10, 25, 50; filtering/sorting/`Skip`/`Take` executed on database. |
| `NFR-USA-001`–`NFR-USA-004` | Role navigation, validation/feedback, confirmation forms | Manual browser & task checks pending | PARTIAL | Verify clear feedback, preserved input, and intentional POSTs. |
| `NFR-ACC-001`–`NFR-ACC-003` | Semantic labels/headings & accessible pagination | Markup & keyboard navigation checks pending | PARTIAL | Verify keyboard traversal, focus visibility, and page state. |
| `NFR-REL-002`, `NFR-REL-003` | Validation/authorization guards & transactional capacity | SQL/HTTP negative and concurrency tests | PARTIAL | Rejected writes roll back; registrations never exceed capacity. |
| `NFR-COM-001`, `NFR-COM-002` | Responsive Razor views & project-owned CSS | Two desktop browsers & mobile/laptop viewports pending | PARTIAL | Record browser versions and tested viewport widths. |
| `AC-011` | Combined NFR quality checks | Combined NFR evaluation pending | PARTIAL | Evaluated across security, usability, accessibility, reliability, and compatibility. |
| `AC-012` | Release artifact (`CampusEvents.sln` Release) & deployment | CI/Release package in Lesson 9; live cloud deployment in Lesson 10 | PARTIAL | Live host URL, schema migration, and smoke tests deferred to Lesson 10. |
| `AC-013` | Root `README.md`, `docs/Production-Readiness.md`, `docs/Operations-SOP.md`, `docs/Recovery-and-Incident-Response.md` | Documentation review pending | IMPLEMENTED—UNVERIFIED | Documents solution structure, prerequisites, migrations, tests, and release handoff. |

## Evidence context

Date: Pending full Lesson 9 run | Environment / dataset: Windows / SQL Server LocalDB (`net11.0`) | Procedure / command or scenario: `dotnet build` and `dotnet test tests\CampusEvents.Tests\CampusEvents.Tests.csproj` | Observed outcome: Pending execution on `lesson-09` | Commit / repository reference: Branch `lesson-09` (`CampusEvents.sln`)
