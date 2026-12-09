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

The repository includes candidate infrastructure and deployment automation:

- `infrastructure/main.bicep`
- `.github/workflows/cems-deploy-azure.yml`

Configure these GitHub Actions secrets in the `production` environment:

| Secret | Purpose |
|---|---|
| `AZURE_CLIENT_ID` | OIDC application/client ID |
| `AZURE_TENANT_ID` | Azure tenant ID |
| `AZURE_SUBSCRIPTION_ID` | Approved Azure subscription ID |
| `AZURE_WEBAPP_NAME` | App Service resource name |
| `AZURE_SQL_MIGRATION_CONNECTION_STRING` | Authorized migration principal connection string |
| `AZURE_WEBAPP_URL` | Deployed HTTPS catalog URL |

Before running the deployment, validate a no-charge or approved-cost Azure plan, configure the App Service runtime connection string, migration identity and SQL firewall. The workflow intentionally does not contain credentials.

## Deployment URL evidence

After an approved Azure deployment succeeds, record the URL and workflow IDs below. Do not claim cloud verification until this section contains a live URL and executed evidence.

- Working deployment URL: **PENDING - not yet verified**
- Successful CI run: **PENDING**
- Successful CD run: **PENDING**
- Commit SHA: **PENDING**
- Database migration state: **PENDING**

## Repository evidence

- Requirements traceability: [RTM.MD](RTM.MD)
- Detailed matrix: [docs/Project1-Traceability.md](docs/Project1-Traceability.md)
- Operational SOP: [docs/Operations-SOP.md](docs/Operations-SOP.md)
- Recovery and incident response: [docs/Recovery-and-Incident-Response.md](docs/Recovery-and-Incident-Response.md)
