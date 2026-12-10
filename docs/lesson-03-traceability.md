# CEMS Lesson 3 — Working Traceability Evidence

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| UC-001 | Events Index and retained Details | Browser catalog and Details scenarios | PARTIAL | Registration availability and Cancelled Details remain open |
| FR-SRH-001–002 | EventsController.Index | SQL Server eligibility and ordering regression | VERIFIED FOR LESSON SLICE | Retained baseline verified in `EventsControllerTests` |
| FR-SRH-003 | Details action and View | Details 404 test and link walk | VERIFIED FOR LESSON SLICE | Retained behavior verified in `EventsControllerTests` |
| FR-SRH-004 / FR-SRH-008 | Details scope | Availability and Cancelled direct-link behavior pending | PARTIAL | Complete availability calculations and previously Published Cancelled-event Details visibility |
| FR-SRH-005–006 | Index predicates and GET form | Combined-filter test and browser criteria | VERIFIED FOR LESSON SLICE | Intersection and public eligibility verified |
| FR-SRH-007 | Index empty state | Zero-match assertion and HTTP 200 browser check | VERIFIED FOR LESSON SLICE | Response and visible message verified |
| FR-SRH-009 | Count, bounds, and navigation | Page cases and navigation checks | VERIFIED FOR LESSON SLICE | Range, links, and carried criteria verified |
| SRS §11 | Page normalization | Boundary tests and malformed GET | VERIFIED FOR LESSON SLICE | First, last, and empty page policies verified |
| NFR-PER-002 | Database query | Query inspection and bounded-row assertions | PARTIAL | Server-side filtering/paging implemented |
| NFR-ACC-001–003 / NFR-COM-002 | Razor and site.css | Keyboard and narrow-viewport inspection | PARTIAL | Accessible labels, focus rings, and responsive grid implemented |
| AC-001 / AC-010 | Catalog and automated checks | Full acceptance evidence | PARTIAL | Final-system acceptance remains open |
