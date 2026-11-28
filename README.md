# ByteForge Portfolio API

Uitgebreide uitleg over de endpoints en de autorisatie staat in [`portfoliositeapi/README.md`](portfoliositeapi/README.md).

## Vereisten

- .NET 10 SDK
- SQL Server lokaal (`localhost`)
- EF Core CLI: `dotnet tool install --global dotnet-ef`

## 1. Database en Identity-migraties

De connection string staat in `portfoliositeapi/appsettings.json` en gebruikt Windows-authenticatie, dus er staat geen wachtwoord in. Pas de migraties toe. Daarmee maak je de database, de Identity-tabellen en de rollen Gast, Editor en Admin aan:

```powershell
cd portfoliositeapi
dotnet ef database update
```

## 2. API starten

```powershell
dotnet run --launch-profile https
```

Swagger: `https://localhost:7240/swagger`

## 3. Gebruikers aanmaken

- **Gast:** registreer via `POST /auth/register` met `{ "email": "...", "wachtwoord": "..." }`. Iedere nieuwe gebruiker krijgt automatisch de rol Gast.
- **Editor / Admin:** registreer de gebruiker eerst als Gast. Vul daarna in `scripts/ken-rol-toe.sql` het e-mailadres en de rol (`Editor` of `Admin`) in en voer het script uit op `ByteForgeDb`, bijvoorbeeld in het Database-venster van Rider.

Na een rolwijziging moet de gebruiker **uitloggen en opnieuw inloggen** (`/auth/logout`, `/auth/login`).

| | Lezen | Aanmaken/wijzigen/verwijderen |
|---|---|---|
| Niet aangemeld | ✓ | 401 |
| Gast | ✓ | 403 |
| Editor / Admin | ✓ | ✓ |

## 4. Tests

Vanuit de root van de repository:

```powershell
dotnet test
```

De tests gebruiken een SQLite-database in het geheugen, dus SQL Server is niet nodig.
