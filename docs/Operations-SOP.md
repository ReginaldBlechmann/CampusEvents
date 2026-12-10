# CEMS Deployment Standard Operating Procedure (SOP)

## Release handoff and provenance

- **Solution / Target Framework:** `CampusEvents.sln` (`src/CampusEvents/CampusEvents.csproj`, `tests/CampusEvents.Tests/CampusEvents.Tests.csproj`) on `net11.0`
- **Source Commit:** Pending (`git rev-parse HEAD` on `lesson-09` / release commit)
- **CI Workflow:** `.github/workflows/cems-ci.yml` (`CEMS CI`)
- **Release Artifact & SHA-256:** Pending build/package output (record exact ZIP/TAR filename and SHA-256 digest before promotion)
- **Target Hosting Environment:** Pending Lesson 10 approved deployment target

## SOP stages

| Stage | Operator action | Required handoff information |
| --- | --- | --- |
| Approve | Confirm change owner, reviewer, target environment, and change window | Approved change record, source commit SHA, artifact SHA-256 checksum |
| Preflight | Verify target SQL Server identity, applied migrations (`__EFMigrationsHistory`), protected configuration, runtime service principal, Data Protection key storage, and backup/recovery point | Verified DB name/server, migration state, secret/key references, backup timestamp, recovery owner |
| Change | Apply reviewed EF Core migrations using the deployment/migration identity; publish/promote the verified Release artifact and set `ASPNETCORE_ENVIRONMENT=Production` | Migration command/output, artifact checksum match, startup log correlation |
| Verify | Run smoke checks: health/startup, public `/Events` search & `10/25/50` paging, authentication, Participant registration/cancellation, Organizer & Administrator workflows, and persistence across restart | Smoke-test results, schema version, correlation/trace IDs |
| Respond | On failure or regression, execute rollback, redeploy, recovery runbook, or escalation without guessing | Failure trigger, responsible owner, preserved evidence, status communication |

## Rollback and non-destructive schema rules

- Never run `EnsureCreated` or drop/recreate a target database.
- A binary rollback restores application code only; it does not automatically reverse schema or data changes. Follow `docs/Recovery-and-Incident-Response.md` for database restoration.
