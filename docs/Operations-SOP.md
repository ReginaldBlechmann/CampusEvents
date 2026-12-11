# CEMS Deployment Standard Operating Procedure (SOP)

## Release handoff and provenance

- **Solution / Target Framework:** `CampusEvents.sln` (`src/CampusEvents/CampusEvents.csproj`, `tests/CampusEvents.Tests/CampusEvents.Tests.csproj`)
- **Source Commit:** `fa3f0b9989f808921f169f50447ee60a4d0b36b3`
- **CI / CD Workflows:** `.github/workflows/cems-ci.yml` (`CEMS CI`) and `.github/workflows/cems-deploy-azure.yml` (`CEMS Azure Deploy`); candidate `.github/workflows/cems-provision-azure.yml`
- **Release Artifact & SHA-256:** Built from `src/CampusEvents/CampusEvents.csproj` (`-c Release`); record exact ZIP filename and SHA-256 digest from CI/publish output before promotion
- **Target Hosting Environment:** Resource Group `rg-cems-yadiel`, Azure App Service `cems-yadiel` (`https://cems-yadiel-h3emagdrftdhh6a4.brazilsouth-01.azurewebsites.net`), Azure SQL `cems-server.database.windows.net` (`cemsdb`, runtime user `cems_runtime`)

## SOP stages

| Stage | Operator action | Required handoff information |
| --- | --- | --- |
| Approve | Confirm change owner, reviewer, target environment, and change window | Approved change record, source commit SHA (`fa3f0b9989f808921f169f50447ee60a4d0b36b3`), artifact SHA-256 checksum |
| Preflight | Verify target SQL Server (`cems-server`), applied migrations (`__EFMigrationsHistory`), App Service settings (`ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__DefaultConnection`, `SeedAccounts__*`), `cems_runtime` user, Data Protection key storage, and backup/recovery point | Verified DB name/server, migration state, secret/key references, backup timestamp, recovery owner |
| Change | Apply reviewed EF Core migrations separately using the approved migration identity; publish/promote the verified Release artifact to `cems-yadiel` (`az webapp deploy` or `.github/workflows/cems-deploy-azure.yml` on `main` after `cems-ci.yml` passes) | Migration command/output, artifact checksum match, startup log correlation via `az webapp log tail` |
| Verify | Run smoke checks: startup/HTTPS, `POST /Account/Login` (`302`), public `/Events` (`200`), search & `10/25/50` paging, Create Event category selection (`Academic`, `Social`, `Career`), Participant registration/cancellation, Organizer & Administrator workflows, and persistence across restart | Smoke-test results, schema version, log/trace correlation |
| Respond | On failure or regression, inspect `az webapp log tail` / workflow logs, execute rollback, redeploy, or recovery runbook without guessing | Failure trigger, responsible owner, preserved evidence, status communication |

## Rollback and non-destructive schema rules

- Never run `EnsureCreated` or drop/recreate `cemsdb`.
- Do not enable `DbInitializer.SeedAsync` sample seeding in `Production`; seed required categories (`Academic`, `Social`, `Career`) and runtime identity data intentionally.
- Do not run automated `dotnet ef database update` inside the HTTP application startup or GitHub deployment workflow.
- A binary rollback restores application code only; it does not automatically reverse schema or data changes. Follow `docs/Recovery-and-Incident-Response.md` for database restoration.