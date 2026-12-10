# CEMS Lesson 4 — Working Traceability Evidence

Date: 2026-12-10
Branch / commit: lesson-04
Application / test target: net11.0
Database environment: Isolated per-test SQL Server databases (`localhost\SQLEXPRESS`) and local Development database
Automated results: 25 executed / 25 passed / 0 failed / 0 skipped
Manual observations: Verified registration, generic invalid-login feedback, local/external ReturnUrl, antiforgery Logout, Participant Area identity display, and seeded Organizer/Administrator roles in browser.

| SRS reference | Implementation | Check | Result |
| --- | --- | --- | --- |
| UC-002, FR-ACC-001–002 | Register action and Identity store | Registration and duplicate email | VERIFIED FOR LESSON SLICE |
| FR-ACC-003–004 | Login and SignInManager | Valid and invalid credentials | VERIFIED FOR LESSON SLICE |
| FR-ACC-005, NFR-SEC-003 | Logout POST | Logout and CSRF protection | VERIFIED FOR LESSON SLICE |
| FR-ACC-006, BR-AUT-001, BR-AUT-004 | Protected endpoints | Anonymous and role access | VERIFIED FOR LESSON SLICE |
| FR-ACC-007 | Local return URL processing | Local and external return URL | VERIFIED FOR LESSON SLICE |
| NFR-SEC-001–002 | Identity configuration and roles | Migration and protected access | VERIFIED FOR LESSON SLICE |
| NFR-SEC-004–005 | Secrets and safe error responses | Source review and UI errors | VERIFIED FOR LESSON SLICE |
| AC-002, AC-010 | Account and regression suites | HTTP, database and browser checks | VERIFIED FOR LESSON SLICE |

Migration upgrade: `AddIdentityAuthentication` applied cleanly; preserved `seed-organizer-001` primary key and `Events.OrganizerId` foreign keys.
