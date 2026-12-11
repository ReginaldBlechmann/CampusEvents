# CEMS Deployment Standard Operating Procedure (SOP)

## Release handoff and provenance

- **Solution / Target Framework:** `CampusEvents.sln` (`src/CampusEvents/CampusEvents.csproj`, `tests/CampusEvents.Tests/CampusEvents.Tests.csproj`, `net11.0`)
- **Deployment Path:** Manual Azure resource provisioning & baseline ZIP deployment + Hybrid CI/CD pipeline (`cems-ci.yml` → `cems-deploy-azure.yml`) with GitHub Actions OIDC
- **Source Commits:**
  - Initial Lesson 10 baseline deployment commit: `fa3f0b9989f808921f169f50447ee60a4d0b36b3`
  - Verified Hybrid OIDC CI/CD deployment commit on `main`: `8b6dca083740da6e3a3e6d9d15d19e2835487369`
- **CI / CD Workflows:**
  - `.github/workflows/cems-ci.yml` (`CEMS CI` — runs on `windows-2025` with SQL Server LocalDB, publishes Release ZIP, records `cems-release.sha256`, and uploads `CemsCi.trx`)
  - `.github/workflows/cems-deploy-azure.yml` (`CEMS Azure Deploy` — gated on `ci` success on `main`, verifies SHA-256 checksum, authenticates via OIDC `azure/login@v3`, deploys via `azure/webapps-deploy@v3`, and runs HTTPS smoke check on `/Events`)
  - Candidate `.github/workflows/cems-provision-azure.yml` + `infrastructure/main.bicep` (reference IaC template; automated path not executed)
- **GitHub Repository Variables (non-secret OIDC & target config):** `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_WEBAPP_NAME` (`cems-yadiel`), `AZURE_WEBAPP_HOSTNAME` (`cems-yadiel-h3emagdrftdhh6a4.brazilsouth-01.azurewebsites.net`) — no `AZURE_CLIENT_SECRET` or publish profile stored
- **Release Artifact & SHA-256:** Built from `src/CampusEvents/CampusEvents.csproj` (`-c Release`); verified automatically against `cems-release.sha256` before deployment (record specific run SHA-256 digest and Actions run URL in `docs/Project1-Traceability.md` if required by submission)
- **Target Hosting Environment:** Resource Group `rg-cems-yadiel`, Windows App Service `cems-yadiel` (`https://cems-yadiel-h3emagdrftdhh6a4.brazilsouth-01.azurewebsites.net`), Azure SQL `cems-server.database.windows.net` (`cemsdb`, runtime user `cems_runtime`)

## SOP stages

| Stage | Operator action | Required handoff information |
| --- | --- | --- |
| Approve | Confirm change owner, reviewer, target environment, and change window | Approved change record, source commit SHA (`8b6dca083740da6e3a3e6d9d15d19e2835487369`), artifact SHA-256 checksum |
| Preflight | Verify target SQL Server (`cems-server.database.windows.net`), database availability/resume state (`cemsdb`), applied migrations (`__EFMigrationsHistory`), App Service settings (`ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__DefaultConnection`, `SeedAccounts__*`), `cems_runtime` user, Data Protection key storage, and backup/recovery point | Verified DB name/server, migration state, secret/key references, backup timestamp, recovery owner |
| Change | Apply reviewed EF Core migrations separately using the approved migration identity; promote the verified Release artifact to `cems-yadiel` via `.github/workflows/cems-deploy-azure.yml` on `main` (gated on `cems-ci.yml`) or authorized manual `az webapp deploy` | Migration command/output, `cems-release.sha256` match, OIDC login & deploy step status, startup log correlation |
| Verify | Run smoke checks: startup/HTTPS (`https://cems-yadiel-h3emagdrftdhh6a4.brazilsouth-01.azurewebsites.net/Events` -> `200`), `POST /Account/Login` (`302`), search & `10/25/50` paging, Create Event category selection (`Academic`, `Social`, `Career`), Participant registration/cancellation, Organizer & Administrator workflows, and persistence across restart/redeploy | Smoke-test results, schema version, log/trace correlation |
| Respond | On failure or regression (e.g., HTTP `500.30` from serverless SQL cold-start timeout or firewall drift), inspect Kudu `LogFiles/eventlog.xml`, `az webapp log tail`, or workflow logs, execute rollback, redeploy, or recovery runbook without guessing | Failure trigger, responsible owner, preserved evidence, status communication |

## Observed operational incident & resolution (2026-12-11)

- **Symptom:** Initial request after ZIP deployment returned `HTTP Error 500.30 - ASP.NET Core app failed to start`.
- **Diagnosis:** Inspection of Kudu `LogFiles/eventlog.xml` revealed `Microsoft.Data.SqlClient.SqlException (Error Number -2): Connection Timeout Expired` during post-login against `tcp:cems-server.database.windows.net,1433` (`cemsdb`) inside `IdentitySeedData.SeedAsync` while the Azure SQL database resumed from an auto-paused state.
- **Resolution:** Verified `cems-server` / `cemsdb` availability and networking in Azure Portal; once `cemsdb` resumed, startup completed cleanly and `/Events` returned HTTP `200` both interactively and in the GitHub Actions live smoke test.

## Rollback and non-destructive schema rules

- Never run `EnsureCreated` or drop/recreate `cemsdb`.
- Do not enable `DbInitializer.SeedAsync` sample seeding in `Production`; seed required categories (`Academic`, `Social`, `Career`) and runtime identity data intentionally (`IdentitySeedData.SeedAsync` only executes when `SeedAccounts` are explicitly configured).
- Do not run automated `dotnet ef database update` inside the HTTP application startup or GitHub deployment workflow.
- A binary rollback restores application code only; it does not automatically reverse schema or data changes. Follow `docs/Recovery-and-Incident-Response.md` for database restoration.
