# Campus Events Management System (CEMS)

ASP.NET Core MVC application for campus event discovery, identity, organizer lifecycle management, registrations and administration.

## Requirements

- .NET 10.0 SDK
- SQL Server LocalDB for development
- Git and GitHub

## Clone, restore, build and test

```powershell
git clone https://github.com/DavG2501/campus-events.git
cd campus-events
dotnet restore .\Cems.slnx
dotnet build .\Cems.slnx -c Release
dotnet test .\Cems.slnx -c Release --no-build
```

The regression project is `tests/Cems.Tests/Cems.Tests.csproj`.

## Run locally

Configure SQL Server LocalDB or an approved disposable SQL Server database:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=CampusEventsDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  }
}
```

Do not commit secrets. Development seed accounts can be supplied through .NET user secrets:

```powershell
dotnet user-secrets set "SeedAccounts:Administrator:Email" "admin@example.test"
dotnet user-secrets set "SeedAccounts:Administrator:Password" "<fictional-test-password>"
dotnet user-secrets set "SeedAccounts:Organizer:Email" "organizer@example.test"
dotnet user-secrets set "SeedAccounts:Organizer:Password" "<fictional-test-password>"
dotnet run
```

Open the HTTPS URL shown by the ASP.NET Core launch profile.

## Database migrations

Apply migrations to an approved development database:

```powershell
dotnet ef database update --project .\CampusEvents.csproj
```

Never point test or migration commands at a production database unless the migration is explicitly authorized.

## CI and Release

`cems-ci.yml` restores, builds, tests, publishes and packages `cems-release.zip`. It also calculates SHA-256 and uploads test/Release evidence as workflow artifacts.

Local Release build:

```powershell
dotnet publish .\CampusEvents.csproj -c Release -o .\publish
Compress-Archive -Path .\publish\* -DestinationPath .\cems-release.zip -Force
Get-FileHash .\cems-release.zip -Algorithm SHA256
```

## Azure deployment

The repository includes infrastructure and deployment automation. CI deploys automatically when changes are pushed to `main`; the same workflow can also be run manually:

- `infrastructure/main.bicep`
- `.github/workflows/cems-deploy-azure.yml`

Configure these GitHub Actions secrets in the `production` environment:

| Secret | Purpose |
|---|---|
| `AZURE_CLIENT_ID` | OIDC application/client ID |
| `AZURE_TENANT_ID` | Azure tenant ID |
| `AZURE_SUBSCRIPTION_ID` | Approved Azure subscription ID |
| `AZURE_WEBAPP_NAME` | App Service resource name |
| `AZURE_WEBAPP_URL` | Deployed HTTPS catalog URL |

Set `NEON_CONNECTION_STRING` directly in the App Service configuration; do not store it in GitHub or commit it. The Neon deployment workflow does not run SQL Server migrations. When configured, the application initializes its PostgreSQL schema at startup with EF Core `EnsureCreated`. Event schedule and audit `DateTime` values use PostgreSQL `timestamp without time zone` to preserve campus-local wall-clock times; startup converts any earlier time-zone-aware columns to Puerto Rico local time.

### One-time production administrator promotion

Public registration creates a regular participant account. After the intended administrator has registered and verified that account can sign in, set the App Service app setting `BootstrapAdmin__Email` to that account's exact email address. On the next production startup, the application assigns the existing account the `Administrator` role without changing its password. Remove `BootstrapAdmin__Email` from App Service settings after the promotion succeeds, then sign out and sign back in to refresh the role claims. If the configured account does not exist, startup fails explicitly; register the account first and retry. Never place passwords in this setting, source control, or chat.

The `CEMS-GitHub-OIDC` app registration must have a federated credential with issuer `https://token.actions.githubusercontent.com`, audience `api://AzureADTokenExchange`, and subject `repo:DavG2501@318819655/campus-events@1352916028:environment:production`.

## Deployment URL evidence

Azure deployment evidence recorded on 2026-12-08:

- Working App Service URL: [https://campus-events-dg.azurewebsites.net](https://campus-events-dg.azurewebsites.net)
- App Service: `campus-events-dg`
- Resource group: `rg-cems`
- Region: `East US`
- Plan: `campus-events-dg-plan` (`F1 Free`)
- HTTPS-only: enabled
- Successful manual deployment ID: `c2ca41d897124fa2a72649db5841f7cf`
- Successful CI run: [48201458338](https://github.com/DavG2501/campus-events/actions/runs/48201458338)
- Commit SHA: `966ae5d02bc030a089f723ca3af2338d207a4d12`
- `/Events` smoke result: **HTTP 500 - SQL persistence is pending**
- Database migration state: **BLOCKED - Azure SQL Free was unavailable; Basic attempts in `eastus`, `northcentralus`, `westus2` and other regions received `RegionDoesNotAllowProvisioning` or subscription location-policy restrictions. Azure Portal also rejected West US 2 before server creation**
- Automated CD run: **PENDING - requires an approved Azure SQL migration connection**

## Repository evidence

- Requirements traceability: [RTM.MD](RTM.MD)
- Detailed matrix: [docs/Project1-Traceability.md](docs/Project1-Traceability.md)
- Operational SOP: [docs/Operations-SOP.md](docs/Operations-SOP.md)
- Recovery and incident response: [docs/Recovery-and-Incident-Response.md](docs/Recovery-and-Incident-Response.md)
