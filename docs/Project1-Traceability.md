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
| `UC-001`, `FR-SRH-001`–`FR-SRH-009`, `AC-001` | `EventsController`, `EventSearchViewModel`, `Index.cshtml`, `Details.cshtml` | Inherited catalog tests in `tests/CampusEvents.Tests/`; live `GET /Events` (HTTP 200) observed on `cems-yadiel` (`2026-12-11`); full filter/paging matrix pending | PARTIAL | Database-side filter, sort, and `Skip`/`Take` paging implemented. |
| `UC-002`, `FR-ACC-001`–`FR-ACC-007`, `AC-002` | `AccountController`, `Program.cs` Identity & rate limiter (`account-post`) | Live `POST /Account/Login` (`302` redirect + `/Events` `200`) observed on `2026-12-11` with seeded accounts; automated auth/limiter tests pending run | PARTIAL | `IdentitySeedData.SeedAsync` runs on startup outside `Development` guard; generic invalid-login feedback and local return URL check retained. |
| `UC-005`, `FR-EVT-001`–`FR-EVT-011`, `BR-EVT-001`–`BR-EVT-010`, `AC-003` | `EventsController`, `EventWriteLock` (`UPDLOCK, HOLDLOCK`) | Create Event workflow and `Academic`, `Social`, `Career` category dropdown verified in `cemsdb` (`2026-12-11`); full lifecycle/interleaving suite pending | PARTIAL | Publish, Organizer Cancel, Edit, and Draft Delete coordinated on Event lock; `DbInitializer` kept gated to `Development` in production. |
| `UC-003`, `UC-004`, `FR-REG-001`–`FR-REG-008`, `AC-004` | `RegistrationService`, `RegistrationsController` | Inherited service/HTTP tests + Lesson 9 transactional cancellation tests; live registration verification in progress | PARTIAL | Registration Cancel acquires `EventWriteLock` before verifying time and ownership. |
| `BR-REG-002`–`BR-REG-004`, `BR-EVT-009`, `BR-CAT-001`–`BR-CAT-002`, `AC-005` | SQL Server unique/FK constraints, `EventWriteLock` transactions | `Categories` (`Academic`, `Social`, `Career`) inserted in `cemsdb`; relational test run pending | PARTIAL | Final-seat and Category uniqueness/deletion guards in place. |
| `UC-006`, `FR-REG-009`, `FR-REG-010`, `AC-006` | `EventsController.Registrations`, `EventRegistrationsViewModel` | Owner/foreign/dual-role HTTP tests; Lesson 9 negative-disclosure checks pending run | PARTIAL | Enforces `Organizer AND (owner OR Administrator)` and logs denied foreign roster attempts. |
| `UC-007`, `UC-008`, `FR-ADM-001`–`FR-ADM-007`, `AC-007` | `AdminController`, `AdminUsersController`, `AdminCategoriesController` | Seeded admin/organizer accounts active in `cemsdb`; admin HTTP/cancellation tests pending run | PARTIAL | Original `OrganizerId` preserved; role changes update `AspNetUserRoles`. |
| `NFR-REL-001`, `AC-008` | EF Core SQL Server persistence & migrations | Live Azure SQL (`cemsdb`) persistence across restart/requests observed `2026-12-11`; full persistence/redeploy checklist pending | PARTIAL | Atomic transactions and migrations govern schema/data state. |
| SRS §11, `NFR-SEC-005`, `AC-009` | `HomeController.Error` (HTTP 500), `Views/Shared/Error.cshtml`, `Program.cs` | Startup failure diagnosed via `az webapp log tail` (`2026-12-11`); non-Development 500 & redaction tests pending run | PARTIAL | Separates expected refusals from unhandled non-Development exceptions. |
| `AC-010` | `tests/CampusEvents.Tests/` cumulative xUnit suite | `.github/workflows/cems-ci.yml` configured for `CampusEvents.sln` and `tests/CampusEvents.Tests/CampusEvents.Tests.csproj`; live CI/test run output pending recording | IMPLEMENTED—UNVERIFIED | Covers pagination, auth, registration capacity, organizer/admin workflows, and Lesson 9 hardening. |
| `NFR-SEC-001` | `[Authorize]`, role checks, ownership filters | Direct HTTP and browser role/owner tests | IMPLEMENTED—UNVERIFIED | Server-side enforcement independent of UI navigation visibility. |
| `NFR-SEC-002` | ASP.NET Core Identity password hashing | Identity configuration & login tests | IMPLEMENTED—UNVERIFIED | Passwords hashed via Identity (`PasswordSignInAsync`). |
| `NFR-SEC-003` | `[ValidateAntiForgeryToken]` & Razor form helpers | Missing-token HTTP tests & form audit | IMPLEMENTED—UNVERIFIED | Applied across state-changing POST actions. |
| `NFR-SEC-004` | User secrets, `appsettings.Development.json`, host config | App settings configured on `cems-yadiel`; repository/secret audit pending | PARTIAL | Production connection string and seed account settings configured in Azure App Service app settings rather than committed to source control. |
| `NFR-PER-001` | Normal browse and `Details` endpoints | Single-user timing up to 500 Events / 2,000 Registrations pending | PARTIAL | Target: ~2 seconds under approved single-user test conditions. |
| `NFR-PER-002` | Database-composed filtered/paged public query | Query composition & pagination tests | IMPLEMENTED—UNVERIFIED | Page sizes 10, 25, 50; filtering/sorting/`Skip`/`Take` executed on database. |
| `NFR-USA-001`–`NFR-USA-004` | Role navigation, validation/feedback, confirmation forms | Manual browser & task checks pending | PARTIAL | Verify clear feedback, preserved input, and intentional POSTs. |
| `NFR-ACC-001`–`NFR-ACC-003` | Semantic labels/headings & accessible pagination | Markup & keyboard navigation checks pending | PARTIAL | Verify keyboard traversal, focus visibility, and page state. |
| `NFR-REL-002`, `NFR-REL-003` | Validation/authorization guards & transactional capacity | SQL/HTTP negative and concurrency tests | PARTIAL | Rejected writes roll back; registrations never exceed capacity. |
| `NFR-COM-001`, `NFR-COM-002` | Responsive Razor views & project-owned CSS | Two desktop browsers & mobile/laptop viewports pending | PARTIAL | Record browser versions and tested viewport widths. |
| `AC-011` | Combined NFR quality checks | Combined NFR evaluation pending | PARTIAL | Evaluated across security, usability, accessibility, reliability, and compatibility. |
| `AC-012` | Release artifact (`CampusEvents.sln` Release) & deployment | Deployed to `cems-yadiel` (`https://cems-yadiel-h3emagdrftdhh6a4.brazilsouth-01.azurewebsites.net`) on `2026-12-11`; CI/CD workflow run URL, SHA-256 digest, and full manual scenario matrix pending completion | PARTIAL | Manual deployment path executed and verified for login and `/Events` catalog access; hybrid CI/CD workflows prepared (`.github/workflows/cems-ci.yml`, `.github/workflows/cems-deploy-azure.yml`) and full acceptance checklist ongoing. |
| `AC-013` | Root `README.md`, `docs/Production-Readiness.md`, `docs/Operations-SOP.md`, `docs/Recovery-and-Incident-Response.md` | Documentation updated on `2026-12-11`; final link/evidence review pending | PARTIAL | Documents solution structure, prerequisites, migrations, tests, and Lesson 10 deployment state. |

## Evidence context

- **Date:** 2026-12-11
- **Environment / dataset:** Windows App Service (`cems-yadiel`, `https://cems-yadiel-h3emagdrftdhh6a4.brazilsouth-01.azurewebsites.net`), Resource Group `rg-cems-yadiel`, Azure SQL (`cems-server.database.windows.net`, database `cemsdb`, runtime user `cems_runtime`), `ASPNETCORE_ENVIRONMENT=Production`, categories `Academic`, `Social`, `Career`
- **Procedure / command or scenario:** Manual deployment to `cems-yadiel`, `az webapp config appsettings list`, `az webapp log tail`, login (`POST /Account/Login` -> `302`), catalog (`GET /Events` -> `200`), and category/event creation verification
- **Observed outcome:** Application boots and serves `/Account/Login` and `/Events` in `Production`; `IdentitySeedData.SeedAsync` seeds/syncs configured roles/accounts; `Academic`, `Social`, and `Career` appear in Create Event category selection. GitHub Actions CI/CD run URL, test pass/fail counts, and Release ZIP SHA-256 digest to be appended once executed.
- **Commit / repository reference:** Commit `fa3f0b9989f808921f169f50447ee60a4d0b36b3` (`CampusEvents.sln`)