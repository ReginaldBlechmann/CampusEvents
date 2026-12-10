# CEMS Lesson 5 — Working Traceability Evidence

Date: 2026-12-10
Branch / commit: lesson-05
Application / test target: net11.0
Database environment: Isolated per-test SQL Server databases (`localhost\SQLEXPRESS`) and local Development database
Automated results: 37 executed / 37 passed / 0 failed / 0 skipped
Manual observations: Verified `/Events/Manage` owner scoping + Location display, `/Events/Create` validation and server-assigned Draft/Owner, `/Events/Edit/{id}` Draft-only ownership enforcement, and public/auth regressions in browser.

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-005`, `FR-EVT-001–003` | `EventsController.Create`, `EventInputModel`, `Create.cshtml` | Create POST/Manage GET; persisted owner, Draft status, and created timestamp | `PARTIAL` | Draft creation and server-assigned ownership implemented; additional UC-005 management behavior remains tracked |
| `FR-EVT-005`, `BR-AUT-002` | `Manage`, `Manage.cshtml` | Unauthorized requests denied; owned list excludes foreign Events; Location displayed | `VERIFIED FOR LESSON SLICE` | Owner-scoped query and role restriction |
| `FR-EVT-004`, `BR-EVT-001`, `BR-EVT-003–004` | `EventInputModel`, Category lookup, Create/Edit POST | Rejected required/whitespace, chronology (including equal start/end), capacity and Category inputs; unchanged Event rows | `PARTIAL` | Field, time, capacity, and Category validation implemented for Draft Create/Edit |
| `FR-EVT-006`, `BR-AUT-004` | Edit GET/POST with ownership and Draft predicates | Owned Draft edit persists approved fields; foreign/Published/Cancelled GET/POST leave rows unchanged | `PARTIAL` | Owned-Draft Edit implemented; the wider FR-EVT-006 lifecycle scope remains tracked |
| `NFR-SEC-003`, `NFR-REL-001–002` | Antiforgery, guarded assignments and save | Tokenless POST rejected; valid write persists; rejected mutations leave rows unchanged | `VERIFIED FOR LESSON SLICE` | Cross-feature security and reliability remain continuing obligations |
| `NFR-USA-002`, `NFR-ACC-001–003`, `NFR-COM-002` | Organizer Razor views and stylesheet | Keyboard focus, responsive layouts, labels, error feedback, and retained input values | `VERIFIED FOR LESSON SLICE` | Accessible form recovery |
| `FR-SRH-009`, `FR-ACC-001–007`, `AC-010` | Inherited catalog, Identity and cumulative test suite | Search/pagination and authentication regression outcomes | `PARTIAL` | Retained catalog and account contracts |
