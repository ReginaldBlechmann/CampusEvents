# Requirements Traceability Matrix

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| UC-001 | `EventsController.Index`, `Details`; Events Razor Views | Catalog and Details browser scenarios | PARTIAL | Public catalog and Details retrieval are implemented. Remaining acceptance behavior: search, Category filtering, pagination, and registration availability. |
| FR-SRH-001 / BR-EVT-005 | `EventsController.Index`; `Views/Events/Index.cshtml` | migrated SQL Server catalog test output and public-list browser observation. | IMPLEMENTED—UNVERIFIED | The public catalog query uses the Published/upcoming predicate. |
| FR-SRH-002 | `EventsController.Index` | ordering assertion output and visible order. | IMPLEMENTED—UNVERIFIED | chronological order and ID tie-breaker are implemented. |
| FR-SRH-003 | `EventsController.Details`; `Views/Events/Details.cshtml` | Required manual Published Details browser scenario; authored automated Draft/missing-ID 404 test. Positive Details automated test is optional. | IMPLEMENTED—UNVERIFIED | Details and controlled missing-resource response are implemented. |
| FR-SRH-004 | `Views/Events/Details.cshtml` | Displayed Event fields and configured capacity | PARTIAL | Current availability requires the active-registration count. |
| FR-SRH-008 | Published-only `Details` query | Direct-link Cancelled Event scenario | DEFERRED | Remaining acceptance behavior: direct Details access to previously Published Cancelled Events with their cancelled status visible. |
| BR-EVT-001 / BR-EVT-003 / BR-EVT-004 | `ApplicationDbContext`; `InitialCemsCatalog` migration | Required applied-schema check-constraint and FK inspection; optional invalid-write integration test. | IMPLEMENTED—UNVERIFIED | Date, capacity, and Category constraints are mapped in the initial migration. |
| BR-CAT-001 | Category relational mapping | Category-name uniqueness scenario | DEFERRED | Remaining acceptance behavior: case-insensitive Category-name uniqueness. |
| BR-CAT-002 | Event–Category restricted-delete mapping | Required migration FK inspection; optional rejected-delete test. | IMPLEMENTED—UNVERIFIED | Restricted Category deletion is configured. |
| NFR-SEC-004–005 / NFR-ACC-002–003 / NFR-COM-002 | Configuration and 404 handling; `Views/Events`; `wwwroot/css/site.css` | safe-config review, keyboard/focus inspection, error-page observation, and viewport checks. | PARTIAL | Security, accessibility, and responsive behavior require environment-specific observations. |
| NFR-PER-001–002 | Composed public query in `EventsController.Index` | generated SQL and executed database-command logs. | PARTIAL | eligibility is evaluated in SQL, but result count remains unbounded in this lesson. |
| AC-001 / AC-005 / AC-008–011 / AC-013 | Relational models, queries, migrations, tests, and setup workflow | actual migration/restart observations, test output, browser checks, and setup/repository references. | PARTIAL | Record requirements individually as their related workflows and checks are completed. |
