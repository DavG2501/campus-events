# Campus Events Management System (CEMS)

Aplicación full-stack de gestión de eventos.

## Requisitos
- .NET 10.0 SDK
- SQL Server LocalDB

## Configuración (User Secrets)
```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=CampusEventsDb;Trusted_Connection=True;"
dotnet user-secrets set "SeedAccounts:Administrator:Email" "admin@campus.local"
dotnet user-secrets set "SeedAccounts:Administrator:Password" "Admin1234"
dotnet user-secrets set "SeedAccounts:Organizer:Email" "organizer@campus.local"
dotnet user-secrets set "SeedAccounts:Organizer:Password" "Organizer1234"