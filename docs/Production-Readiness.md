# CEMS Production Readiness & Operational Control Register

## Configuration and asset inventory

| Configuration or asset | Development source | Production owner or source | Required review |
| --- | --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | Local user secrets / test connection | Hosting secret store / managed identity | Encrypted transport, isolated target, least-privilege runtime account |
| `SeedAccounts:*` | Lesson 4 Development user secrets | Not deployed to production | Seeding gated to `Development` environment |
| `ASPNETCORE_ENVIRONMENT` | Local launch profile / test host | Host deployment configuration | Set to `Production` on live host |
| Application time-zone identifier | Approved application time-zone policy | Host config & policy owner | Explicit zone/DST policy; UTC converted consistently (`BLOCKED—POLICY UNDECIDED` until approved) |
| Identity application cookie | Identity cookie configuration | Application / deployment owner | `Secure` over HTTPS, `HttpOnly`, `SameSite`, explicit lifetime/renewal |
| ASP.NET Core Data Protection key ring | Local developer profile | Protected persistent storage & key custodian | Survives restart and is shared across instances when needed |
| Proxy, TLS, ports, SQL network access | Local development host | Infrastructure / cloud operator | Trusted proxy sources only, TLS enforced, SQL network access restricted |
| `RateLimiting:AccountPost:*` | App configuration / test override | Application maintainer & host config | Tune permit limit/window for campus NAT & traffic patterns |
| `Logging:LogLevel:Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware` | `appsettings.Development.json` (`Information`) | Host logging configuration & operator | Approve sink, access control, and retention policy |

## Privilege separation matrix

| Authority | CEMS responsibility | Privileges that belong elsewhere |
| --- | --- | --- |
| Application runtime SQL principal | Execute EF Core / Identity queries and writes required by CEMS requests | Server administration, schema migration, unrestricted `db_owner`, `sa` |
| Migration / deployment SQL principal | Apply reviewed EF Core migrations during authorized release steps | Everyday web request handling |
| SQL Server instance administrator / DBA | Manage SQL instance, provision accounts, coordinate backups and restores | Automatic use as web application runtime login |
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
| `OPS-ACCOUNT` | Application maintainer | `Program.cs`, `AccountController.cs`, HTTP tests | `account-post` fixed-window limiter + `lockoutOnFailure: false` review | NOT VERIFIED | Run Lesson 9 HTTP limiter tests; confirm production budget & lockout policy |
| `OPS-HTTP-LOG` | Application / host operator | `AddHttpLogging`, `UseHttpLogging`, test sink | Metadata-only fields (`RequestMethod`, `RequestPath`, `ResponseStatusCode`, `Duration`, `CombineLogs = true`) | NOT VERIFIED | Verify GET/429/500 & redaction test; approve production sink/retention |
| `OPS-PRIV` | Deployment operator / DBA | SQL runtime vs migration principals | Privilege separation matrix documented; live SQL check pending | NOT VERIFIED | Provision separate runtime & migration principals in test/host environment |
| `OPS-SECRETS` | Host security owner | Data Protection key ring, cookie, TLS/proxy | Key persistence, cookie flags, and proxy rules | NOT VERIFIED | Configure persistent key ring and TLS/proxy rules in Lesson 10 |
| `OPS-DATA` | Data / privacy owner | `AdminUsersController`, `AdminController`, `EventsController` | Structured security events & negative-disclosure tests | NOT VERIFIED | Verify negative-disclosure tests; confirm retention & disclosure policy |
| `OPS-SUPPLY` | Release maintainer | `CampusEvents.sln`, NuGet packages, `.github/workflows/cems-ci.yml` | Vulnerability audit, release ZIP/SHA-256, and CI workflow | NOT VERIFIED | Run `dotnet list package --vulnerable --include-transitive` and CI check |
| `OPS-RECOVERY` | DBA / backup / security owner | `docs/Operations-SOP.md`, `docs/Recovery-and-Incident-Response.md` | Restore rehearsal or incident tabletop | NOT VERIFIED | Approve RPO/RTO targets and complete one isolated rehearsal |
