# Campus Events Management System (CEMS)

CEMS is a server-rendered ASP.NET Core MVC/Razor application with Identity, EF Core, SQL Server, project-owned CSS, and an xUnit test project targeting `net11.0`.

## Repository layout

- `CampusEvents.sln`: solution file
- `src/CampusEvents/`: MVC web application, models, services, views, and EF Core migrations
- `tests/CampusEvents.Tests/`: relational SQL Server and authenticated HTTP regression tests
- `docs/Project1-Traceability.md`: SRS requirements and acceptance evidence
- `docs/Production-Readiness.md`: configuration inventory, privilege matrix, data exposure review, and operational controls
- `docs/Operations-SOP.md`: release, preflight, migration, smoke-test, and rollback procedure
- `docs/Recovery-and-Incident-Response.md`: SQL outage/restore runbook and security incident playbook
- `.github/workflows/cems-ci.yml`: reusable GitHub Actions CI quality gate and Release ZIP builder
- `.github/workflows/cems-deploy-azure.yml`: gated OIDC deployment pipeline to Azure App Service (`cems-yadiel`)
- `.github/workflows/cems-provision-azure.yml`: candidate infrastructure provisioning workflow (`infrastructure/main.bicep`)

## Prerequisites and Development configuration

Verify your local tooling before building or running tests:

- .NET SDK (`net11.0`) — check with `dotnet --info` and `dotnet --version`
- EF Core CLI tools — check with `dotnet ef --version`
- SQL Server or SQL Server LocalDB

From `src/CampusEvents`, configure Development user secrets (never commit secrets or production connection strings):

```cmd
cd src\CampusEvents
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=CampusEventsDev;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
dotnet user-secrets set "SeedAccounts:Organizer:Email" "organizer@example.edu"
dotnet user-secrets set "SeedAccounts:Organizer:Password" "ChangeMe123!"
dotnet user-secrets set "SeedAccounts:Administrator:Email" "admin@example.edu"
dotnet user-secrets set "SeedAccounts:Administrator:Password" "ChangeMe123!"
cd ..\..
```

## Database and application

From the repository root:

```cmd
dotnet ef migrations list --project src\CampusEvents\CampusEvents.csproj
dotnet ef database update --project src\CampusEvents\CampusEvents.csproj
dotnet run --project src\CampusEvents\CampusEvents.csproj
```

Stop the web server with `Ctrl+C` when finished.

## Automated tests

The test suite uses isolated SQL Server / LocalDB databases per test fixture. From the repository root:

```cmd
dotnet test tests\CampusEvents.Tests\CampusEvents.Tests.csproj --logger "console;verbosity=minimal"
```

## Security, error handling, and operational docs

- Protected actions enforce server-side role/ownership authorization and anti-forgery tokens (`[ValidateAntiForgeryToken]`).
- Account form POST endpoints (`/Account/Login` and `/Account/Register`) use the `account-post` rate limiter and return HTTP `429` when exceeded.
- Non-Development unexpected exceptions route to `/Home/Error` (HTTP `500`) and render `Views/Shared/Error.cshtml` without leaking stack traces, SQL details, or credentials.
- Event mutations (`Edit`, `Publish`, `Cancel`, `DeleteConfirmed`), registration creation, and registration cancellation coordinate through `EventWriteLock` (`UPDLOCK, HOLDLOCK`) inside SQL Server transactions.
- See `docs/Production-Readiness.md`, `docs/Operations-SOP.md`, and `docs/Recovery-and-Incident-Response.md` for operational and incident procedures.

## Release and deployment (Lesson 10)

- **Deployment Path Executed:** Manual Azure provisioning + manual baseline ZIP verification followed by Hybrid GitHub Actions CI/CD (`cems-ci.yml` → `cems-deploy-azure.yml`) using passwordless OpenID Connect (OIDC) authentication.
- **Live Hosting Environment:** Resource Group `rg-cems-yadiel`, Windows App Service `cems-yadiel` (`https://cems-yadiel-h3emagdrftdhh6a4.brazilsouth-01.azurewebsites.net`), Azure SQL `cems-server.database.windows.net` (`cemsdb`, runtime user `cems_runtime`).
- **Local Release Publish:**
  ```cmd
  dotnet publish src\CampusEvents\CampusEvents.csproj -c Release -o .artifacts\CampusEvents-Release
  ```
- See `docs/Project1-Traceability.md` and `docs/Operations-SOP.md` for verified commit SHAs, workflow configuration, and acceptance evidence.
