# CEMS Production Readiness & Operational Control Register

## Configuration and asset inventory

| Configuration or asset | Development source | Production owner or source | Required review |
| --- | --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | Local user secrets / test connection | Azure App Service (`cems-yadiel`) app setting `ConnectionStrings__DefaultConnection` (`cems_runtime` on `cemsdb`) | Encrypted transport (`Encrypt=True`), isolated target, least-privilege runtime account (`db_datareader`, `db_datawriter`) |
| `SeedAccounts:*` | Local user secrets | Configured in Azure App Service (`cems-yadiel`) app settings (`admin@campus.local`, `organizer@campus.local`) | `IdentitySeedData.SeedAsync` only executes when `SeedAccounts` are configured (commit `1f340409`); `DbInitializer.SeedAsync` remains gated to `Development` |
| `ASPNETCORE_ENVIRONMENT` | Local launch profile / test host | Azure App Service (`cems-yadiel`) app setting (`Production`) | Set to `Production` on live host |
| GitHub Actions OIDC identity (`cems-y-github-dep...`) | N/A | Entra ID App Registration federated to `ReginaldBlechmann/CampusEvents` (`refs/heads/main`) with GitHub repository variables (`AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_WEBAPP_NAME`, `AZURE_WEBAPP_HOSTNAME`) | Passwordless short-lived OIDC token scoped to `main` branch; no stored `AZURE_CLIENT_SECRET` or publish profile |
| Application time-zone identifier | Approved application time-zone policy | Host config & policy owner | Explicit zone/DST policy; UTC converted consistently (`BLOCKED—POLICY UNDECIDED` until approved) |
| Identity application cookie | Identity cookie configuration | Application / deployment owner | `Secure` over HTTPS, `HttpOnly`, `SameSite`, explicit lifetime/renewal |
| ASP.NET Core Data Protection key ring | Local developer profile | Protected persistent storage & key custodian | Survives restart and is shared across instances when needed |
| Proxy, TLS, ports, SQL network access | Local development host | Azure SQL (`cems-server.database.windows.net`) & App Service (`cems-yadiel`) | Trusted proxy sources only, TLS 1.2+ / `Encrypt=True`, SQL network access restricted |
| `RateLimiting:AccountPost:*` | App configuration / test override | Application maintainer & host config | Tune permit limit/window for campus NAT & traffic patterns |
| `Logging:LogLevel:Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware` | `appsettings.Development.json` (`Information`) | Azure App Service (`cems-yadiel`, `WEBSITE_HTTPLOGGING_RETENTION_DAYS=3`) | Approve sink, access control, and retention policy |

## Privilege separation matrix

| Authority | CEMS responsibility | Privileges that belong elsewhere |
| --- | --- | --- |
| Application runtime SQL principal (`cems_runtime`) | Execute EF Core / Identity queries and writes required by CEMS requests (`db_datareader`, `db_datawriter`) | Server administration, schema migration, unrestricted `db_owner`, `sa` |
| Migration / deployment SQL principal | Apply reviewed EF Core migrations during authorized release steps | Everyday web request handling |
| GitHub Actions OIDC deployment principal | Authenticate via short-lived OIDC token on `main` and deploy tested Release ZIP to `cems-yadiel` | Subscription-wide Owner, schema DDL migrations, reading production secrets |
| SQL Server instance administrator / DBA | Manage SQL instance (`cems-server`), provision accounts, coordinate backups and restores | Automatic use as web application runtime login |
| Identity / security authority | Govern privileged account provisioning and role assignment where separated | Automatic equivalence with CEMS `Organizer` or `Administrator` |
| Data / privacy owner | Approve registration data access, retention, disclosure, and incident decisions | Authority merely from holding database or server access |

## Participant and sensitive data inventory

| Data or association | Used for | Ordinary authorized audience | Exposure and retention review |
| --- | --- | --- | --- |
| `ApplicationUser.DisplayName` and `Email` | Display name, sign-in, registration roster | Account holder; authorized Organizer roster; Admin user view | Exclude from HTTP logs, security events, and public/error responses; retention per privacy owner |
| Identity role membership & login state | Authorization and account governance | Server authorization & authorized role admins | Fresh sign-in required for existing cookies to reflect role changes |
| `Event.OrganizerId` | Ownership and foreign-Event authorization | Server authorization & management views | Retained on Event across cross-owner Admin cancellation |
| `Registration` user–Event association & timestamp | Current registration, capacity count, `My Registrations` | Participant (own rows); authorized Organizer roster | Retention/archival policy owned by data/privacy authority |
| Privileged security actions | Role grant/revoke, cross-owner Admin cancel, denied foreign roster | Authorized security/operations reviewers | Log action, actor ID, target ID, outcome, UTC time, trace ID; never log roster or secrets |
| SQL backups, diagnostics, release artifacts | Recovery, troubleshooting, reproducible deployment | Designated operators / release reviewers | Store encrypted/restricted; never commit secrets, `.bak`, or roster exports |

## Operational control and release-decision record

| Control ID | Owner | Environment and artifact | Check / observation | Status | Decision or next action |
| --- | --- | --- | --- | --- | --- |
| `OPS-ACCOUNT` | Application maintainer | `Program.cs`, `AccountController.cs`, `cems-yadiel` | Login (`POST /Account/Login` -> `302`) verified in `Production` (`2026-12-11`); `IdentitySeedData` guarded when `SeedAccounts` absent (`1f340409`); automated tests executed in CI | PARTIAL | Confirm production rate-limit budget & lockout policy |
| `OPS-HTTP-LOG` | Application / host operator | `AddHttpLogging`, `UseHttpLogging`, `cems-yadiel` (`az webapp log tail`, Kudu `eventlog.xml`) | Metadata-only fields (`RequestMethod`, `RequestPath`, `ResponseStatusCode`, `Duration`, `CombineLogs = true`); live `200`/`302` logs and redacted `500.30` diagnostic verified `2026-12-11` | PARTIAL | Confirm retention policy (`WEBSITE_HTTPLOGGING_RETENTION_DAYS=3`) |
| `OPS-PRIV` | Deployment operator / DBA | Azure SQL (`cemsdb`, `cems_runtime`) | Runtime connection uses `cems_runtime` on `cemsdb`; migration/admin separation documented; serverless database resume verified `2026-12-11` | PARTIAL | Confirm least-privilege roles (`db_datareader`, `db_datawriter`) and temporary migration firewall cleanup |
| `OPS-SECRETS` | Host security owner | `cems-yadiel` App Settings, GitHub Variables, Data Protection | Production settings stored in Azure App Service app settings; GitHub Actions uses passwordless OIDC (`azure/login@v3`) with non-secret repository variables and no stored client secret | PARTIAL | Verify Data Protection key persistence across restarts and TLS/proxy rules |
| `OPS-DATA` | Data / privacy owner | `AdminUsersController`, `AdminController`, `EventsController` | `Academic`, `Social`, `Career` categories populated in `cemsdb`; automated negative-disclosure tests executed in CI | PARTIAL | Confirm retention & disclosure policy with data owner |
| `OPS-SUPPLY` | Release maintainer | `CampusEvents.sln`, `.github/workflows/cems-ci.yml`, `.github/workflows/cems-deploy-azure.yml` | End-to-end gated CI (`windows-2025` + LocalDB + `CemsCi.trx` + SHA-256 verification) and OIDC deployment to `cems-yadiel` executed and passed on `main` (`8b6dca083740da6e3a3e6d9d15d19e2835487369`, `2026-12-11`) | VERIFIED FOR LESSON SLICE | Retain CI/CD run URL, `CemsCi.trx` test count, and Release ZIP SHA-256 digest in submission notes; automated IaC (`cems-provision-azure.yml`) remains unexecuted (`PARTIAL`) |
| `OPS-RECOVERY` | DBA / backup / security owner | `docs/Operations-SOP.md`, `docs/Recovery-and-Incident-Response.md` | Recovery runbook documented; isolated restore rehearsal not yet executed | NOT VERIFIED | Approve RPO/RTO targets and complete one isolated rehearsal |
