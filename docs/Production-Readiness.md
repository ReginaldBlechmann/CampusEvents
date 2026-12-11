# CEMS Production Readiness & Operational Control Register

## Configuration and asset inventory

| Configuration or asset | Development source | Production owner or source | Required review |
| --- | --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | Local user secrets / test connection | Azure App Service (`cems-yadiel`) app setting `ConnectionStrings__DefaultConnection` (`cems_runtime` on `cemsdb`) | Encrypted transport (`Encrypt=True`), isolated target, least-privilege runtime account (`db_datareader`, `db_datawriter`) |
| `SeedAccounts:*` | Local user secrets | Configured in Azure App Service (`cems-yadiel`) app settings (`admin@campus.local`, `organizer@campus.local`) | `IdentitySeedData.SeedAsync` runs on startup; `DbInitializer.SeedAsync` remains gated to `Development` |
| `ASPNETCORE_ENVIRONMENT` | Local launch profile / test host | Azure App Service (`cems-yadiel`) app setting (`Production`) | Set to `Production` on live host |
| Application time-zone identifier | Approved application time-zone policy | Host config & policy owner | Explicit zone/DST policy; UTC converted consistently (`BLOCKED—POLICY UNDECIDED` until approved) |
| Identity application cookie | Identity cookie configuration | Application / deployment owner | `Secure` over HTTPS, `HttpOnly`, `SameSite`, explicit lifetime/renewal |
| ASP.NET Core Data Protection key ring | Local developer profile | Protected persistent storage & key custodian | Survives restart and is shared across instances when needed |
| Proxy, TLS, ports, SQL network access | Local development host | Azure SQL (`cems-server`) & App Service (`cems-yadiel`) | Trusted proxy sources only, TLS 1.2+ / `Encrypt=True`, SQL network access restricted |
| `RateLimiting:AccountPost:*` | App configuration / test override | Application maintainer & host config | Tune permit limit/window for campus NAT & traffic patterns |
| `Logging:LogLevel:Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware` | `appsettings.Development.json` (`Information`) | Azure App Service (`cems-yadiel`, `WEBSITE_HTTPLOGGING_RETENTION_DAYS=3`) | Approve sink, access control, and retention policy |

## Privilege separation matrix

| Authority | CEMS responsibility | Privileges that belong elsewhere |
| --- | --- | --- |
| Application runtime SQL principal (`cems_runtime`) | Execute EF Core / Identity queries and writes required by CEMS requests (`db_datareader`, `db_datawriter`) | Server administration, schema migration, unrestricted `db_owner`, `sa` |
| Migration / deployment SQL principal | Apply reviewed EF Core migrations during authorized release steps | Everyday web request handling |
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
| `OPS-ACCOUNT` | Application maintainer | `Program.cs`, `AccountController.cs`, `cems-yadiel` | Login (`POST /Account/Login` -> `302`) verified in `Production` (`2026-12-11`); limiter tests & lockout policy check pending | PARTIAL | Run Lesson 9/10 HTTP limiter tests; confirm production budget & lockout policy |
| `OPS-HTTP-LOG` | Application / host operator | `AddHttpLogging`, `UseHttpLogging`, `cems-yadiel` (`az webapp log tail`) | Metadata-only fields (`RequestMethod`, `RequestPath`, `ResponseStatusCode`, `Duration`, `CombineLogs = true`); live `200`/`302` logs verified `2026-12-11` | PARTIAL | Verify 429/500 & redaction test; confirm retention policy |
| `OPS-PRIV` | Deployment operator / DBA | Azure SQL (`cemsdb`, `cems_runtime`) | Runtime connection uses `cems_runtime` on `cemsdb`; migration/admin separation documented | PARTIAL | Confirm least-privilege roles (`db_datareader`, `db_datawriter`) and temporary migration firewall cleanup |
| `OPS-SECRETS` | Host security owner | `cems-yadiel` App Settings & Data Protection | Production settings stored in Azure App Service app settings; key persistence/TLS/proxy check pending | PARTIAL | Verify Data Protection key persistence across restarts and TLS/proxy rules |
| `OPS-DATA` | Data / privacy owner | `AdminUsersController`, `AdminController`, `EventsController` | `Academic`, `Social`, `Career` categories populated in `cemsdb`; negative-disclosure tests pending | PARTIAL | Verify negative-disclosure tests; confirm retention & disclosure policy |
| `OPS-SUPPLY` | Release maintainer | `CampusEvents.sln`, `.github/workflows/cems-ci.yml`, `.github/workflows/cems-deploy-azure.yml` | Workflows aligned to `CampusEvents.sln`, `src/CampusEvents/CampusEvents.csproj`, `tests/CampusEvents.Tests/CampusEvents.Tests.csproj`; live CI run pending | PARTIAL | Execute CI/CD workflows, record SHA-256 & run URLs, and run vulnerability audit |
| `OPS-RECOVERY` | DBA / backup / security owner | `docs/Operations-SOP.md`, `docs/Recovery-and-Incident-Response.md` | Recovery runbook documented; isolated restore rehearsal not yet executed | NOT VERIFIED | Approve RPO/RTO targets and complete one isolated rehearsal |