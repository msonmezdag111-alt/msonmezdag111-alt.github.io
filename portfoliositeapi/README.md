# ByteForge Portfolio API

## 1. Projectbeschrijving

De ByteForge Portfolio API is de backend van de ByteForge-portfolio website. De API is ontwikkeld met ASP.NET Core en maakt het mogelijk om projecten en blogposts te beheren.

De API gebruikt SQL Server voor het opslaan van gegevens en ondersteunt CRUD-functionaliteiten (Create, Read, Update, Delete).

Gebruikersaccounts lopen via ASP.NET Core Identity met EF Core. Iedereen mag projecten en blogposts lezen. Alleen een aangemelde gebruiker met de rol Editor of Admin mag ze aanmaken, wijzigen en verwijderen.

## 2. Gebruikte technologieën

- C#
- .NET 10
- ASP.NET Core Minimal API
- Entity Framework Core 10
- SQL Server
- Swagger / OpenAPI
- Dependency Injection
- ASP.NET Core Identity (EF Core-opslag, authenticatiecookie, rollen en policies)
- xUnit, WebApplicationFactory en SQLite in-memory voor tests

## 3. Functionaliteiten

De API ondersteunt het beheren van projecten en blogposts.

Voor beide onderdelen zijn de volgende functionaliteiten beschikbaar:

- Alle gegevens ophalen.
- Een specifiek item ophalen op basis van ID.
- Nieuwe items aanmaken.
- Bestaande items aanpassen.
- Items verwijderen.

## 4. Projectstructuur

De belangrijkste mappen en bestanden:

- `Auth`: bevat de rolnamen (`Roles.cs`) en de autorisatie-policies (`Policies.cs`).
- `Data`: bevat AppDbContext voor de databaseverbinding. Deze erft van `IdentityDbContext` en zet de rollen Gast, Editor en Admin via seed-data in de database.
- `DTOs`: bevat de Data Transfer Objects.
- `Endpoints`: bevat de HTTP-endpoints voor projecten en blogposts (`Endpoints.cs`), registratie/login (`AuthEndpoints.cs`) en de beheerroute (`AdminEndpoints.cs`).
- `Models`: bevat de database-entiteiten.
- `Services`: bevat de CRUD-logica.
- `Migrations`: bevat de Entity Framework Core-databasemigraties.
- `Program.cs`: configureert de applicatie, registreert services en start de Endpoints-klasse.
- `appsettings.json`: bevat de configuratie, waaronder de databaseverbinding.
- `portfoliositeapi.csproj`: bevat de projectinstellingen en NuGet-package dependencies.

Naast deze map, in de root van de repository:

- `portfoliositeapi.sln`: de solution met de API en het testproject.
- `portfoliositeapi.Tests`: het xUnit-testproject.
- `scripts/ken-rol-toe.sql`: lokaal script om een gebruiker de rol Editor of Admin te geven.
- `coverlet.runsettings`: instellingen voor de code coverage.

## 5. Installatie

### Vereisten

- .NET 10 SDK
- SQL Server
- JetBrains Rider of Visual Studio
- Entity Framework Core CLI

### Repository downloaden

```powershell
git clone <repository-url>
cd portfoliositeapi
```

### Dependencies installeren

```powershell
dotnet restore
```

## 6. Database configureren

De databaseverbinding wordt ingesteld in `appsettings.json`.

Voorbeeld:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=ByteForgeDb;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Pas indien nodig de servernaam aan naar je eigen SQL Server-configuratie.

### Migratie voor Identity aanmaken (eenmalig)

Door Identity zijn er nieuwe tabellen (AspNetUsers, AspNetRoles, AspNetUserRoles, enz.) en de seed-rollen bijgekomen. Maak daarvoor eenmalig een migratie aan in de map `portfoliositeapi`:

```powershell
dotnet ef migrations add AddIdentity
```

### Database aanmaken of bijwerken

Voer het volgende commando uit:

```powershell
dotnet ef database update
```

Hiermee worden alle Entity Framework Core-migraties toegepast op de database. Daarna bestaan de rollen Gast, Editor en Admin in de tabel `AspNetRoles`.

### Geen wachtwoorden of sleutels in de repository

- De connection string gebruikt Windows-authenticatie (`Trusted_Connection=True`), dus er staat geen wachtwoord in.
- Heb je toch een SQL-login met wachtwoord nodig, zet de connection string dan in User Secrets (die staan buiten de repository):

```powershell
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=...;Database=ByteForgeDb;User Id=...;Password=...;TrustServerCertificate=True;"
```

- De tests maken hun gebruikers en wachtwoorden tijdens het draaien aan met willekeurige waarden.
- Voor `portfoliositeapi.http` staan e-mailadres en wachtwoord in `http-client.private.env.json`. Dat bestand staat in `.gitignore`. Voorbeeld:

```json
{
  "dev": {
    "email": "jouw@email.nl",
    "wachtwoord": "<kies zelf een wachtwoord>"
  }
}
```

## 7. Applicatie starten

Start de API met het https-profiel. Het authenticatiecookie wordt alleen via HTTPS verstuurd:

```powershell
dotnet run --launch-profile https
```

De lokale URL wordt weergegeven in de terminal.

## 8. Swagger

Swagger wordt automatisch ingeschakeld wanneer de applicatie in de Development-omgeving draait.

Open de volgende URL in je browser:

```text
https://localhost:<port>/swagger
```

Vervang `<port>` door de poort die in de terminal wordt weergegeven.

Met Swagger kunnen de beschikbare API-endpoints worden bekeken en getest. Log eerst in via `POST /auth/login`. De browser bewaart het cookie en stuurt het daarna automatisch mee met de schrijfverzoeken.

## 9. API-endpoints

### Projects

| Methode | Endpoint | Beschrijving |
|---|---|---|
| GET | `/projects` | Alle projecten ophalen |
| GET | `/projects/{id}` | Project ophalen op ID |
| POST | `/projects` | Nieuw project aanmaken |
| PUT | `/projects/{id}` | Project aanpassen |
| DELETE | `/projects/{id}` | Project verwijderen |

### Blogposts

| Methode | Endpoint | Beschrijving |
|---|---|---|
| GET | `/blogposts` | Alle blogposts ophalen |
| GET | `/blogposts/{id}` | Blogpost ophalen op ID |
| POST | `/blogposts` | Nieuwe blogpost aanmaken |
| PUT | `/blogposts/{id}` | Blogpost aanpassen |
| DELETE | `/blogposts/{id}` | Blogpost verwijderen |

### Accounts

| Methode | Endpoint | Toegang | Beschrijving |
|---|---|---|---|
| POST | `/auth/register` | iedereen | Account aanmaken met `{ "email", "wachtwoord" }`. Krijgt de rol Gast. |
| POST | `/auth/login` | iedereen | Inloggen. Geeft het cookie `portfolio.auth` terug. |
| POST | `/auth/logout` | aangemeld | Uitloggen, het cookie wordt verwijderd. |
| GET | `/auth/me` | aangemeld | E-mailadres en de rollen die in het huidige cookie staan. |
| POST | `/admin/gebruikers/{email}/editor` | Admin | Uitbreiding: geeft een bestaande gebruiker de rol Editor. |

## 10. Authenticatie en autorisatie

### Registratie en login

De registratie- en loginroutes zijn zelf gebouwd in `Endpoints/AuthEndpoints.cs`:

- `/auth/register` maakt met `UserManager.CreateAsync` een `IdentityUser` aan (gebruikersnaam = e-mailadres) en geeft hem met `UserManager.AddToRoleAsync` de rol **Gast**. Bij een ongeldig wachtwoord of een bestaand e-mailadres komt er `400` met de foutmeldingen van Identity terug.
- `/auth/login` controleert het wachtwoord met `SignInManager.PasswordSignInAsync`. Bij succes zet Identity een authenticatiecookie. Een fout wachtwoord geeft `401`. Na 5 mislukte pogingen wordt het account tijdelijk geblokkeerd.

Het cookie is ingesteld in `Program.cs`:

| Instelling | Waarde | Waarom |
|---|---|---|
| `HttpOnly` | true | JavaScript kan het cookie niet uitlezen. |
| `SecurePolicy` | Always | Het cookie gaat alleen over HTTPS. |
| `SameSite` | Strict | Frontend en API staan voor de browser op één site (Vite-proxy lokaal, nginx in productie), dus het cookie hoeft nooit cross-site mee. Sinds opdracht 6; daarvoor `None`. |
| Redirects | 401 / 403 | Een API stuurt geen redirect naar een loginpagina, maar een statuscode. |

### Rollen en policies

De rollen staan in `Auth/Roles.cs` en worden via seed-data (`AppDbContext.OnModelCreating`) in de database gezet. De policies staan in `Auth/Policies.cs`:

| Policy | Toegestane rollen | Gebruikt voor |
|---|---|---|
| `Gast` | Gast, Editor, Admin | `/auth/me` |
| `Editor` | Editor, **Admin** | POST, PUT en DELETE op `/projects` en `/blogposts` |
| `Admin` | Admin | `/admin/...` |

Admin heeft schrijfrechten omdat die rol expliciet in de policy `Editor` staat (`RequireRole(Roles.Editor, Roles.Admin)`). Admin erft niets automatisch.

### Wie mag wat?

| Verzoek | Niet aangemeld | Gast | Editor | Admin |
|---|---|---|---|---|
| GET projecten/blogposts | 200 | 200 | 200 | 200 |
| POST/PUT/DELETE projecten/blogposts | **401** | **403** | 2xx | 2xx |
| POST `/admin/gebruikers/{email}/editor` | **401** | **403** | **403** | 204 |

De API controleert dit zelf met `.RequireAuthorization(Policies.Editor)` op de endpoints. De statuscodes 401 en 403 komen uit de cookie-events in `Program.cs`.

### Editor of Admin toekennen (handmatig)

Een nieuwe gebruiker is altijd Gast. Editor en Admin ken je lokaal toe:

1. Registreer de gebruiker via `POST /auth/register`.
2. Open `scripts/ken-rol-toe.sql`, vul `@Email` en `@Rol` (`Editor` of `Admin`) in en voer het uit op je lokale database:

```powershell
sqlcmd -S localhost -d ByteForgeDb -E -i ..\scripts\ken-rol-toe.sql
```

   Je kunt het script ook in Rider (Database-venster), SSMS of Azure Data Studio uitvoeren. Het script voegt een rij toe aan `AspNetUserRoles` en vernieuwt de `SecurityStamp` van de gebruiker.

3. Als er een Admin is, kan die ook de beheerroute gebruiken: `POST /admin/gebruikers/{email}/editor`.

### Na een rolwijziging opnieuw inloggen

De rollen worden bij het inloggen in het cookie gezet. Een wijziging in de database staat dus niet meteen in een bestaand cookie. Na een rolwijziging moet de gebruiker uitloggen (`POST /auth/logout`) en opnieuw inloggen. Met `GET /auth/me` zie je welke rollen in het huidige cookie staan. Het SQL-script en de beheerroute vernieuwen ook de security stamp. Daardoor wordt een oud cookie bij de periodieke controle van Identity (standaard elke 30 minuten) ongeldig. De test `RolWijziging_WordtPasActiefNaOpnieuwInloggen` laat dit gedrag zien.

### Koppeling met de React-frontend (opdracht 5)

- De React-app in `../frontend` gebruikt deze API via de Vite-proxy: de browser roept `/api/projects` aan op `localhost:5173`, en Vite stuurt dat door naar `https://localhost:7240/projects`. Voor de browser is dat dezelfde origin, dus het cookie gaat mee zonder CORS-verzoek.
- Na een paginaverversing vraagt React met `GET /auth/me` op of de gebruiker nog is ingelogd en welke rollen hij heeft. Uitloggen gaat via `POST /auth/logout`. Beide routes bestonden al, dus er waren geen nieuwe accountroutes nodig.
- CORS met `AllowCredentials` (origins in `appsettings.Development.json`) blijft nodig als de frontend later rechtstreeks een API op een andere origin aanroept. Zie de root-README voor de cookie- en CSRF-instellingen bij deployment.

### Invoercontrole

`Endpoints/Validatie.cs` controleert POST en PUT op `/projects` en `/blogposts`, nadat de rol is gecontroleerd:

| Veld | Regel |
|---|---|
| `titel` | verplicht, maximaal 100 tekens |
| `beschrijving` (project) | verplicht |
| `categorie` (project) | maximaal 50 tekens |
| `gitHubUrl` (project) | leeg, of een geldige http(s)-URL |
| `inhoud` (blogpost) | verplicht |

Bij een fout komt er `400` terug met `errors` per veld (ValidationProblem), en er wordt niets opgeslagen. De React-app toont deze fouten bij het juiste formulierveld.

## 11. Architectuur

De applicatie maakt gebruik van een scheiding tussen endpoints, services, DTO's en database-entiteiten.

- **Endpoints:** ontvangen HTTP-verzoeken en sturen de juiste responses terug.
- **Services:** voeren de CRUD-operaties uit en communiceren met de database.
- **DTOs:** bepalen welke gegevens worden ontvangen en teruggestuurd door de API.
- **AppDbContext:** verzorgt de communicatie tussen Entity Framework Core en SQL Server.
- **Dependency Injection:** zorgt ervoor dat benodigde services automatisch beschikbaar worden gesteld aan de endpoints.

De services worden geregistreerd in `Program.cs` en via constructor injection beschikbaar gesteld.

## 12. Testen

Het testproject `portfoliositeapi.Tests` staat in dezelfde solution en gebruikt xUnit. Elke test heeft de blokken `// Arrange`, `// Act` en `// Assert`.

### Tests uitvoeren

Vanuit de root van de repository:

```powershell
dotnet test
```

Er is geen SQL Server nodig. De tests gebruiken een SQLite-database in het geheugen.

### Opzet

| Soort | Bestanden | Wat wordt getest |
|---|---|---|
| Unit tests | `Unit/ProjectServiceTests.cs`, `Unit/BlogpostServiceTests.cs` | De CRUD-logica van de services rechtstreeks, met een eigen lege SQLite-database per test. |
| Integratietests | `Integration/ProjectEndpointsTests.cs`, `Integration/BlogpostEndpointsTests.cs` | Alle CRUD-routes via echte HTTP-verzoeken, per rol (niet aangemeld, Gast, Editor, Admin). |
| Integratietests | `Integration/AuthEndpointsTests.cs` | Registratie (rol Gast), login met cookie, foute logins, `/auth/me`, logout en opnieuw inloggen na een rolwijziging. |
| Integratietests | `Integration/AdminEndpointsTests.cs` | De beheerroute: 204 voor Admin, 403 voor Gast en Editor, 401 zonder aanmelding, 404 voor een onbekende gebruiker. |

De integratietests starten de echte API met `WebApplicationFactory<Program>` (`Helpers/PortfolioApiFactory.cs`). Alleen SQL Server wordt vervangen door SQLite in-memory. Identity, het cookie, de policies en de endpoints zijn dezelfde als in productie. Testgebruikers loggen in via de echte route `/auth/login`. Er is geen nep-authenticatie, dus de 401- en 403-tests controleren het echte gedrag.

### Onderbouwing van de coverage

Voor elke CRUD-route zijn alle uitkomsten getest:

| Route | 200/201/204 | 404 | 401 | 403 | Editor | Admin |
|---|---|---|---|---|---|---|
| GET `/projects`, `/blogposts` | ✓ (alle rollen) | n.v.t. | n.v.t. | n.v.t. | ✓ | ✓ |
| GET `/{id}` | ✓ | ✓ | n.v.t. | n.v.t. | – | – |
| POST | ✓ 201 + Location | n.v.t. | ✓ | ✓ | ✓ | ✓ |
| PUT `/{id}` | ✓ 200 | ✓ | ✓ | ✓ | ✓ | ✓ |
| DELETE `/{id}` | ✓ 204 | ✓ | ✓ | ✓ | ✓ | ✓ |

- Na een geweigerd verzoek (401/403) controleert de test ook dat er niets in de database is veranderd.
- Na een geslaagd verzoek controleert de test wat er echt in de database staat, niet alleen de response.
- De unit tests dekken elke methode van `ProjectService` en `BlogpostService`, met zowel het gevonden als het niet-gevonden pad.
- In totaal zijn er 80 testgevallen (18 unit, 62 integratie). Daarvan zijn er 3 voor de invoercontrole: lege of ongeldige velden geven 400 en wijzigen niets.

### Coverage meten

```powershell
dotnet test --settings coverlet.runsettings --collect:"XPlat Code Coverage"
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"portfoliositeapi.Tests/TestResults/*/coverage.cobertura.xml" -targetdir:coveragereport -reporttypes:Html
```

Open daarna `coveragereport/index.html`. De gegenereerde migratiebestanden tellen niet mee (zie `coverlet.runsettings`). `TestResults/` en `coveragereport/` staan in `.gitignore`.

