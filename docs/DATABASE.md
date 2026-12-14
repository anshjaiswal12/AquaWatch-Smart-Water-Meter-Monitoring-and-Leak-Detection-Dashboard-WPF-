# Database

AquaWatch stores data in SQL Server (LocalDB for development) using **EF Core 8 code-first migrations**. Only the `AquaWatch.Data` project talks to EF Core. Everything else uses the repository interfaces in `AquaWatch.Core`.

## Schema

```mermaid
erDiagram
    ZONE ||--o{ METER : "contains (restrict delete)"
    METER ||--o{ READING : "records (cascade delete)"
    METER ||--o{ ALERT : "raises (cascade delete)"

    ZONE {
        int Id PK
        string Name UK
        string Description
    }
    METER {
        int Id PK
        string SerialNumber UK
        string CustomerName
        string Address
        int ZoneId FK
        string Status
        date InstalledOn
        datetime2 LastReadingAt
    }
    READING {
        int Id PK
        int MeterId FK
        datetime2 TimestampUtc "index with MeterId"
        float VolumeLitres
        float FlowRateLitresPerMinute
    }
    ALERT {
        int Id PK
        int MeterId FK
        string Type
        string Severity
        string Message
        datetime2 DetectedAtUtc
        bool IsAcknowledged
        datetime2 AcknowledgedAtUtc
    }
```

## Rules enforced by the model

| Rule | Where |
|---|---|
| Unique meter serial number | unique index `IX_Meters_SerialNumber` |
| Unique zone name | unique index `IX_Zones_Name` |
| Readings of one meter in a time range are fast | composite index `(MeterId, TimestampUtc)` |
| Deleting a meter deletes its readings and alerts | `ON DELETE CASCADE` |
| Deleting a zone that still has meters is refused | `ON DELETE NO ACTION` (EF `Restrict`) |
| Enums stored as readable text | `HasConversion<string>()` |

Mapping lives in `src/AquaWatch.Data/Persistence/Configurations/` (one `IEntityTypeConfiguration<T>` per entity).

## Seed data

The database is seeded with the simulated fleet defined in `AquaWatch.Core` (`SimulatedFleet`): **4 zones and 25 meters**. The seed uses `HasData`, so the same serial numbers are used by the Api simulator. Seeded rows are part of the migration. Changing the fleet means adding a new migration.

## Applying migrations

Prerequisites: .NET 8 SDK and the local tool manifest (`dotnet tool restore`, which installs `dotnet-ef` 8.0.34).

The connection string is read from the `ConnectionStrings__AquaWatch` environment variable. It is never stored in source code.

PowerShell:

```powershell
$env:ConnectionStrings__AquaWatch = "Server=(localdb)\MSSQLLocalDB;Database=AquaWatch;Integrated Security=true;TrustServerCertificate=true"
dotnet tool restore
dotnet ef database update --project src/AquaWatch.Data --startup-project src/AquaWatch.Data
```

Create a new migration after changing the model:

```powershell
dotnet ef migrations add <Name> --project src/AquaWatch.Data --startup-project src/AquaWatch.Data
```

Generate a SQL script (for review or deployment) without touching a database:

```powershell
dotnet ef migrations script --idempotent --project src/AquaWatch.Data --startup-project src/AquaWatch.Data -o AquaWatch.sql
```

## Verifying in SSMS or Visual Studio

Open *SQL Server Object Explorer*, connect to `(localdb)\MSSQLLocalDB`, and check that database `AquaWatch` exists with tables `Zones` (4 rows), `Meters` (25 rows), `Readings`, `Alerts`, and `__EFMigrationsHistory`.
