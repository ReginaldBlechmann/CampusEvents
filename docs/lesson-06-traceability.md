# CEMS Lesson 6 — Working Traceability Evidence

Date: 2026-12-10
Branch / commit: lesson-06
Application / test target: net11.0
Database environment: Isolated per-test SQL Server databases (`localhost\SQLEXPRESS`) and local Development database
Automated results: 57 executed / 57 passed / 0 failed / 0 skipped
Manual observations: Verified `/Events/Manage` lifecycle controls and `TempData` status/error messages, Publish & Cancel transitions and time guards, direct `/Events/Details/{id}` access for Cancelled Events while excluded from `/Events` catalog, safe GET `/Events/Delete/{id}` confirmation + POST `DeleteConfirmed`, and Published/Draft Edit with Cancelled refusal.

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-005`, `FR-EVT-007`, `BR-EVT-002` | `EventsController.Publish`, Manage POST form, injected clock | Publish success, status mismatch, exact/past/1-second boundary start, own/foreign ID tests; SQL snapshots | `VERIFIED FOR LESSON SLICE` | Strictly future start (`StartDateTime > now`) and Draft status enforced |
| `FR-EVT-008`, `BR-EVT-005`, `FR-SRH-001–002`, `FR-SRH-009` | Inherited Index `search/categoryId/page/pageSize` query | Search/filter/page-size tests before/after Publish and Cancel; browser records | `VERIFIED FOR LESSON SLICE` | 10/25/50 page-size behavior and deterministic ordering preserved |
| `FR-EVT-009`, `BR-EVT-006` | `EventsController.Cancel`, Manage POST form | Cancel success, repeated request, exact/past start, ownership tests | `VERIFIED FOR LESSON SLICE` | Saved row compared before/after each refusal |
| `FR-EVT-010`, `FR-SRH-008`, `BR-EVT-007` | Persisted Cancelled state; Details accepts Published/Cancelled only | Direct link HTTP 200, visible cancellation notice, catalog exclusion, republish refusal | `VERIFIED FOR LESSON SLICE` | Cancelled is terminal; Draft Details returns 404 |
| `FR-EVT-011`, `BR-EVT-008` | Delete confirmation GET; guarded `DeleteConfirmed` POST | GET-no-write, valid Draft POST, wrong-state and foreign-ID checks | `PARTIAL` | Requires a current-Registration count check in Lesson 7 |
| `FR-EVT-004`, `FR-EVT-006`, `BR-EVT-009–010` | Draft/Published Edit GET/POST; original input/Category validation; Cancelled rejection | Valid Published update, forged fields, invalid Category, Cancelled Edit tests | `PARTIAL` | Requires an authoritative current-Registration count and capacity floor in Lesson 7 |
| `FR-EVT-005`, `FR-ACC-006`, `BR-AUT-001–002`, `BR-AUT-004` | Owned Manage and per-action role/ownership checks | Real HTTP auth, ownership and direct POST tests | `PARTIAL` | Secures Organizer endpoints; Participant and Administrator endpoints remain tracked |
| `NFR-SEC-001`, `NFR-SEC-003` | Role and owner guards; POST antiforgery | Missing-token, anonymous, non-Organizer, forged-ID requests | `VERIFIED FOR LESSON SLICE` | Server-enforced even without UI controls |
| `NFR-USA-003–004`, `NFR-ACC-001–003` | Confirmation View; error/status messages; semantic controls and CSS | Keyboard, focus, viewport, accessibility and feedback observations | `VERIFIED FOR LESSON SLICE` | Semantic `role="status"` and `role="alert"` regions |
| `NFR-REL-001–002`, `AC-003`, `AC-005`, `AC-009–010` | Guarded mutations, persisted Event entity, cumulative test suite | Test output, SQL row comparisons, manual browser observations | `PARTIAL` | Registration/capacity concurrency boundaries follow in Lessons 7 & 9 |
