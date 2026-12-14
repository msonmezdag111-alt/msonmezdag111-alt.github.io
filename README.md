# ByteForge Portfolio

Een portfoliowebsite met een React-frontend, een beveiligde ASP.NET Core-API en SQL Server.

| Map | Inhoud |
|---|---|
| `frontend/` | React-app (Vite, JavaScript), opdracht 5 |
| `portfoliositeapi/` | ASP.NET Core Minimal API met Identity, opdracht 3 en 4 |
| `portfoliositeapi.Tests/` | xUnit-tests van de API |
| `scripts/ken-rol-toe.sql` | Lokaal script om een gebruiker Editor of Admin te maken |
| `compose.yaml`, `*/Dockerfile` | Containers voor database, API en frontend, opdracht 6 |
| `.github/workflows/deploy.yml` | Tests, build en publicatie naar Azure, opdracht 6 |
| `docs/AZURE_STAPPEN.md` | Eenmalige Azure-opzet en EF Core-migraties op Azure |

Uitgebreide uitleg over de endpoints en de autorisatie staat in [`portfoliositeapi/README.md`](portfoliositeapi/README.md).

## Vereisten

- .NET 10 SDK
- SQL Server 2022 (Developer of Express) lokaal, plus SQL Server Management Studio (SSMS) om de database te bekijken
- EF Core CLI: `dotnet tool install --global dotnet-ef`
- Node.js 20 of nieuwer (voor de frontend)

## 0. SQL Server klaarzetten

1. Installeer **SQL Server 2022 Developer** (gratis) of **Express** via https://www.microsoft.com/sql-server/sql-server-downloads, en installeer **SSMS**.
2. Controleer dat SQL Server draait: druk op de Windows-toets, typ `services.msc` en zoek **SQL Server (MSSQLSERVER)**. De status moet **Wordt uitgevoerd** zijn. Staat hij stil, klik dan met de rechtermuisknop op **Starten**.
3. Open SSMS en maak verbinding met server `localhost` en **Windows-verificatie**. Lukt dat, dan kan de API de database ook bereiken.
4. De connection string staat in `portfoliositeapi/appsettings.json`:
   ```
   Server=localhost;Database=ByteForgeDb;Trusted_Connection=True;TrustServerCertificate=True;
   ```
   Heb je **SQL Server Express** geïnstalleerd, dan heet de server meestal `localhost\SQLEXPRESS`. Pas in dat geval `Server=` aan. De database `ByteForgeDb` hoef je niet zelf aan te maken; dat doen de migraties in stap 1.

## 1. Database en Identity-migraties

De connection string staat in `portfoliositeapi/appsettings.json` en gebruikt Windows-authenticatie, dus er staat geen wachtwoord in. Pas de migraties toe. Daarmee maak je de database, de Identity-tabellen en de rollen Gast, Editor en Admin aan:

```powershell
cd portfoliositeapi
dotnet ef database update
```

Controleer daarna in SSMS: onder **Databases** staat `ByteForgeDb`, met de tabellen `Projects`, `Blogposts` en de Identity-tabellen (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, ...). In `AspNetRoles` staan de rollen Gast, Editor en Admin.

## 2. API starten

```powershell
dotnet run --launch-profile https
```

Swagger: `https://localhost:7240/swagger`. Gebruik het https-profiel: het cookie heeft `SecurePolicy.Always`.

## 3. Frontend starten

Open **een tweede terminal** in de hoofdmap:

```powershell
cd frontend
npm ci
npm run dev
```

Open **http://localhost:5173**. Bij volgende starts is `npm run dev` genoeg.

De Vite-ontwikkelserver stuurt verzoeken naar `/api` door naar ASP.NET op `https://localhost:7240`. Draait de API op een ander adres? Kopieer dan `frontend/.env.example` naar `frontend/.env.local`, pas `VITE_API_TARGET` aan (zonder `/api`) en start Vite opnieuw.

## 4. Gebruikers aanmaken

- **Gast:** registreer via **Registreren** in de React-app (of `POST /auth/register` met `{ "email": "...", "wachtwoord": "..." }`). Iedere nieuwe gebruiker krijgt automatisch de rol Gast.
- **Editor / Admin:** registreer de gebruiker eerst als Gast. Maak hem daarna Editor of Admin met `scripts/ken-rol-toe.sql`:
  1. Open het script in SSMS (**File > Open > File**) en kies bovenaan de database `ByteForgeDb`.
  2. Vul bij `@Email` het e-mailadres in en bij `@Rol` `Editor` of `Admin`.
  3. Voer het **hele** script uit (**Execute**). Onderaan zie je de gebruiker met zijn rollen.

  Of vanuit de hoofdmap: `sqlcmd -S localhost -d ByteForgeDb -E -i scripts/ken-rol-toe.sql`.
- **Een Admin kan iemand Editor maken** via `POST /admin/gebruikers/{email}/editor` in Swagger (eerst inloggen als Admin via `POST /auth/login`).
- **Voorgestelde testaccounts:** `gast@test.nl` (Gast), `editor@test.nl` (Editor) en `admin@test.nl` (Admin). Kies zelf een wachtwoord van minimaal 8 tekens met een hoofdletter, kleine letter, cijfer en leesteken.

Controleren wie welke rol heeft (SSMS, database `ByteForgeDb`):

```sql
SELECT u.Email, r.Name AS Rol
FROM AspNetUsers u
LEFT JOIN AspNetUserRoles ur ON ur.UserId = u.Id
LEFT JOIN AspNetRoles r ON r.Id = ur.RoleId
ORDER BY u.Email;
```

Na een rolwijziging moet de gebruiker **uitloggen en opnieuw inloggen**. De rollen staan in het cookie, en `/auth/me` geeft de rollen uit het huidige cookie terug.

| | Lezen | Aanmaken/wijzigen/verwijderen |
|---|---|---|
| Niet aangemeld | ✓ | 401 |
| Gast | ✓ | 403 |
| Editor / Admin | ✓ | ✓ |

## 5. Tests

Vanuit de root van de repository:

```powershell
dotnet test
```

De tests gebruiken een SQLite-database in het geheugen, dus SQL Server is niet nodig.

Uitvoer (einde, 10 december 2026). De bestaande backendtests en de drie nieuwe tests voor de invoercontrole slagen:

```
[xUnit.net 00:00:05.62]   Finished:    portfoliositeapi.Tests
  portfoliositeapi.Tests test net10.0 succeeded (6,9s)

Test summary: total: 80; failed: 0; succeeded: 80; skipped: 0; duration: 6,9s
Build succeeded with 12 warning(s) in 24,9s
```

## 6. Frontend bouwen

```powershell
cd frontend
npm run build
```

Vite zet de React-app om naar statische bestanden in `frontend/dist` (staat in `.gitignore`). Uitvoer (10 december 2026):

```
> byteforge-frontend@1.0.0 build
> vite build

vite v7.3.7 building client environment for production...
✓ 54 modules transformed.
dist/index.html                   0.41 kB │ gzip:  0.27 kB
dist/assets/index-eAc3rq1R.css    2.45 kB │ gzip:  0.99 kB
dist/assets/index-Dz8794Yk.js   247.52 kB │ gzip: 78.02 kB
✓ built in 718ms
```

---

## Hoe frontend, API en database lokaal samenwerken

```
Browser ──▶ Vite (http://localhost:5173)
              │  /projects, /blogposts, /login …  → React Router
              │  /api/...  → Vite-proxy, haalt /api weg
              ▼
           ASP.NET Core-API (https://localhost:7240)  /projects, /blogposts, /auth/...
              │  Identity-cookie portfolio.auth controleren, rol checken (policy Editor)
              ▼
           SQL Server (ByteForgeDb) via EF Core
```

- **React** toont de pagina's met React Router en haalt alle gegevens bij de API op. De projecten komen dus niet meer uit de array in `projects.js` van de oude statische site, maar uit SQL Server.
- **Vite-proxy** (`frontend/vite.config.js`): de browser praat alleen met `localhost:5173`. Verzoeken naar `/api/...` stuurt Vite door naar de API. Mijn API-routes beginnen zonder `/api` (bijvoorbeeld `/projects`), daarom haalt de proxy met `rewrite` het voorvoegsel weg. Voor de browser komt alles van één origin, dus het cookie gaat mee.
- **API-client** (`frontend/src/api/client.js`): één `apiRequest`-functie zet `/api` voor het pad, stuurt `credentials: "include"` mee en zet foutantwoorden om in een `ApiError` met status, melding en fouten per veld.
- **Inloggen**: `POST /auth/login` met `{ email, wachtwoord }`. `SignInManager` controleert het wachtwoord en de API zet het **HttpOnly**-cookie `portfolio.auth`. React kan dat cookie niet lezen en bewaart zelf geen wachtwoord, token of sleutel (niet in de code en niet in localStorage of sessionStorage).
- **Na een paginaverversing** roept `AuthProvider` (`frontend/src/auth/AuthContext.jsx`) `GET /auth/me` aan. De API geeft `{ email, rollen }` terug, of 401 als niemand is ingelogd.
- **Uitloggen**: `POST /auth/logout` verwijdert het cookie.

### Wie mag wat?

| Pagina of actie | Niet ingelogd | Gast | Editor / Admin |
|---|---|---|---|
| Projecten en blogposts bekijken (overzicht en detail) | ✓ | ✓ | ✓ |
| Registreren, inloggen | ✓ | – | – |
| Toevoegen, wijzigen, verwijderen | knoppen verborgen, API geeft 401 | knoppen verborgen, API geeft 403 | ✓ |

Alle inhoud is openbaar, omdat het een portfolio is. Alleen beheren vereist een account met de rol Editor of Admin. Het verbergen van knoppen in React is **geen beveiliging**: de API controleert bij iedere schrijfactie zelf de rol met `.RequireAuthorization(Policies.Editor)`. Komt er toch een 401 of 403 terug, dan toont React wat dat betekent: niet (meer) ingelogd, of ingelogd met een rol die dit niet mag.

### Waar vind je de code?

| Bestand | Wat doet het? |
|---|---|
| `frontend/src/pages/ProjectsPage.jsx` | Haalt projecten op, beheert de schermstatus en kiest tussen toevoegen en wijzigen. |
| `frontend/src/pages/ProjectPage.jsx` | Detailpagina van één project, met laden, niet gevonden en fout. |
| `frontend/src/pages/BlogpostsPage.jsx`, `BlogpostPage.jsx` | Hetzelfde voor blogposts. |
| `frontend/src/pages/LoginPage.jsx`, `RegisterPage.jsx` | Inloggen en registreren (nieuw account = Gast). |
| `frontend/src/components/ProjectForm.jsx`, `BlogpostForm.jsx` | Verzamelen de invoer, controleren die en roepen de callback `onSave` aan. |
| `frontend/src/components/ProjectCard.jsx`, `BlogpostCard.jsx` | Tonen één item als kaart, met een link naar de detailpagina. |
| `frontend/src/components/ErrorMessage.jsx` | Toont een `ApiError`, inclusief de fouten per veld bij een 400. |
| `frontend/src/api/projects.js`, `blogposts.js`, `auth.js` | Functies per route en HTTP-methode. |
| `frontend/src/api/client.js` | Centrale `fetch`-functie: API-pad, cookies en foutafhandeling. |
| `frontend/src/auth/AuthContext.jsx` | Houdt de aanmeldstatus en `canEdit` bij. |
| `portfoliositeapi/Endpoints/Endpoints.cs` | CRUD-routes met `.RequireAuthorization(Policies.Editor)` op POST, PUT en DELETE. |
| `portfoliositeapi/Endpoints/AuthEndpoints.cs` | Registreren (rol Gast), inloggen, uitloggen en `/auth/me`. |
| `portfoliositeapi/Endpoints/Validatie.cs` | Invoercontrole op de server; geeft 400 met fouten per veld. |

### Schermtoestanden

- **Laden**: `status === "loading"` toont "Projecten laden…" (`role="status"`).
- **Leeg**: `status === "empty"` toont "Er zijn nog geen projecten."
- **Mislukt**: `status === "error"` toont dat de lijst niet beschikbaar is, met de foutmelding.
- **Id bestaat niet**: op de detailpagina geeft een 404 (of 400 bij een id als `abc`) de status `notfound`.
- **Uitkomst van een actie**: na opslaan of verwijderen staat er een melding met `role="status"`. Een fout staat met `role="alert"` in beeld, inclusief de invoerfouten van de API.
- **Verwijderen** vraagt eerst bevestiging met `window.confirm`.

### Snel wisselen tussen details (les 9)

`ProjectPage` en `BlogpostPage` maken in `useEffect` per id een `AbortController`. Wisselt het id, dan breekt de cleanup-functie het vorige verzoek af, en `if (controller.signal.aborted) return;` voorkomt dat een laat antwoord de state nog aanpast. Zo blijft uiteindelijk het laatst gekozen item in beeld. Testen: zet in DevTools *Network → Slow 3G* aan en wissel snel tussen twee projecten.

### Volg één verzoek door de code

Bij het toevoegen van een project:

1. `ProjectForm` controleert de invoer en geeft de waarden via `onSave` aan `ProjectsPage`.
2. `ProjectsPage` roept `createProject` aan (`editing` is `null`).
3. `apiRequest` stuurt `POST /api/projects` met JSON en het cookie. Vite maakt daar `POST /projects` van.
4. De API controleert het cookie en de rol (401/403), daarna de invoer (400).
5. `ProjectService` slaat het project op in SQL Server.
6. De API antwoordt met `201 Created`. React laadt de lijst opnieuw en toont "Project opgeslagen."

### Controleren of alles werkt

1. Registreer een account: de loginpagina meldt dat je de rol Gast hebt. Log in: rechtsboven staat `e-mail · Gast` en er zijn geen beheerknoppen.
2. Stuur als Gast via Swagger `POST /projects`: de API geeft zelf 403.
3. Maak het account Editor met `scripts/ken-rol-toe.sql`, log uit en weer in: de beheerknoppen verschijnen.
4. Voeg een project en een blogpost toe, wijzig ze en verwijder ze. Probeer ook een titel met alleen spaties of een ongeldige GitHub-link.
5. **Ververs de pagina (F5)** na elke actie: de wijzigingen staan er nog, want ze komen uit SQL Server. Controleer ook in de database (`SELECT * FROM Projects`).
6. Open `/projects/99999`: je ziet "Project niet gevonden". Stop de API: je ziet dat de lijst niet beschikbaar is.
7. Bekijk in **DevTools → Network** bij elke actie de methode, URL, JSON en statuscode.

---

## Cookie- en CSRF-instellingen die aandacht vragen vóór deployment

> **Uitgevoerd in opdracht 6** (zie onderaan): nginx in de frontendcontainer stuurt `/api` door, dus frontend en API staan op één site. `SameSite` staat nu op `Strict` en antiforgery is toegevoegd. Hieronder staat de afweging zoals ik die in opdracht 5 maakte.

Lokaal lijkt alles één origin dankzij de Vite-proxy. Online hoeft dat niet zo te zijn, en de proxy bestaat daar niet. Let op het volgende:

- **`SecurePolicy = Always` en HTTPS**: laten zo. De server moet HTTPS gebruiken, met `UseHttpsRedirection` en HSTS.
- **`HttpOnly = true`**: laten zo. Dan kan JavaScript, en dus ook een eventuele XSS-aanval, het cookie niet uitlezen.
- **`SameSite`** staat nu op `None`. Dat is alleen nodig als frontend en API op **verschillende sites** draaien (bijvoorbeeld `msonmezdag111-alt.github.io` en `byteforge-api.azurewebsites.net`). Dan:
  - moet CORS de exacte frontend-origin toestaan (`Cors:AllowedOrigins`, geen `*`) met `AllowCredentials()`;
  - moet de hosting of reverse proxy `/api` naar de API doorsturen (zoals de Vite-proxy nu lokaal doet), of moet `apiRequest` in `frontend/src/api/client.js` de volledige API-URL gebruiken;
  - kan het cookie toch geweigerd worden, omdat steeds meer browsers third-party cookies blokkeren.

  **Beter**: zet frontend en API op dezelfde site. Bijvoorbeeld de build van React in `wwwroot` van de API, of de API op `api.jouwdomein.nl` naast `www.jouwdomein.nl`. Zet `SameSite` dan op `Lax` (of `Strict`).
- **CSRF**: de browser stuurt het cookie automatisch mee. Een andere website zou dus kunnen proberen een POST, PUT of DELETE uit te voeren namens een ingelogde Editor. Met `SameSite=None` beschermt het cookie daar zelf niet tegen.
  - De schrijfroutes verwachten JSON (`Content-Type: application/json`). Een gewoon HTML-formulier van een andere site kan dat niet sturen, en een `fetch` met JSON of DELETE vraagt eerst een CORS-preflight, die alleen de toegestane origin doorlaat. Dat helpt, maar is geen volledige bescherming.
  - Voeg vóór deployment ASP.NET Core **antiforgery** toe. De API geeft dan een token uit, en `apiRequest` stuurt dat bij iedere schrijfactie mee in een header (bijvoorbeeld `X-XSRF-TOKEN`). Een extra Origin-controle, zoals in MovieLab les 10, helpt lokaal, maar is samen met `SameSite` geen volledige CSRF-bescherming.
  - Uitloggen gaat bewust via POST en niet via GET.
- **CORS**: houd `Cors:AllowedOrigins` per omgeving precies gelijk aan de echte frontend-URL. Gebruik geen `localhost` in productie.
- **Rollen in het cookie**: een rolwijziging is pas zichtbaar na opnieuw inloggen, of na de controle van de security stamp (standaard elke 30 minuten). Houd daar rekening mee bij het intrekken van rechten.
- **Vite-proxy bestaat niet in productie**: `npm run build` maakt statische bestanden in `frontend/dist`. De hosting moet `/api` naar ASP.NET sturen en alle andere paden naar `index.html` (voor React Router).
- **Geheimen**: connection strings met een wachtwoord horen in User Secrets of in omgevingsvariabelen op de server, nooit in de frontend of in git.

---

# Opdracht 6: containers, CI/CD en Azure

**Live:** https://byteforge-web.VUL-IN.azurecontainerapps.io

```
Browser ──HTTPS──▶ byteforge-web  (Container App: nginx + React-build)
                     ├─ /projects/3, /login …  → index.html (SPA-fallback), React Router toont de pagina
                     └─ /api/...               → haalt /api weg en stuurt door naar byteforge-api
                                                   │
                                     byteforge-api (Container App: ASP.NET Core, poort 8080)
                                                   │  EF Core (UseSqlServer)
                                     Azure SQL Database  ByteForgeDb
```

Nginx in de frontendcontainer doet in productie wat de Vite-proxy lokaal doet. Voor de browser
komen frontend en API van hetzelfde domein. Daardoor is geen CORS nodig en kan het cookie `SameSite=Strict` zijn.

## Lokaal met Docker Compose

Vereist: Docker Desktop.

```powershell
copy .env.example .env      # macOS/Linux: cp .env.example .env. Vul daarna eigen wachtwoorden in (zonder $-teken)
docker compose up -d --build
```

Open **http://localhost:8080**. Compose start drie containers:

| Service | Image | Wat |
|---|---|---|
| `db` | `mcr.microsoft.com/mssql/server:2022-latest` (bestaande image) | SQL Server met het benoemde volume `sqldata` |
| `api` | gebouwd uit `portfoliositeapi/Dockerfile` | past bij het starten de migraties toe en maakt het Admin-account uit `.env` aan |
| `web` | gebouwd uit `frontend/Dockerfile` | nginx met de React-build, `/api` gaat naar `api:8080` |

> Op een Mac met Apple Silicon draait de SQL Server-image via emulatie. Zet in Docker Desktop
> *Use Rosetta for x86_64/amd64 emulation* aan als de container niet start.

Lokaal is er geen certificaat. Daarom zet Compose `Security__AllowHttpCookies=true`. Op Azure staat dat uit
en zijn de cookies altijd `Secure`.

### Configuratie invullen

Alle instellingen komen uit omgevingsvariabelen. Lokaal staan de waarden in `.env`. Dat bestand staat in `.gitignore` en wordt nooit gecommit; `.env.example` bevat alleen voorbeeldwaarden.

| Variabele in `.env` | Gebruikt voor |
|---|---|
| `SA_PASSWORD` | wachtwoord van SQL Server in de container `db`; zit ook in de connection string van `api` |
| `ADMIN_EMAIL`, `ADMIN_PASSWORD` | het Admin-account dat de API bij het starten aanmaakt als het nog niet bestaat |

Wachtwoorden: minimaal 8 tekens met hoofdletter, kleine letter, cijfer en leesteken, en zonder `$`.

### Migraties toepassen

- **Lokaal (Compose):** automatisch. `compose.yaml` zet `Database__MigrateOnStartup=true`, waardoor de API bij het starten `Database.MigrateAsync()` uitvoert.
- **Azure:** eenmalig handmatig vanaf je laptop, zie stap 3 in [docs/AZURE_STAPPEN.md](docs/AZURE_STAPPEN.md):
  ```powershell
  dotnet ef database update --project portfoliositeapi --connection "<Azure SQL connection string>"
  ```
  Bij een nieuwe migratie herhaal je dit vóór je publiceert.

### Testrollen beschikbaar maken

| Rol | Lokaal (Compose) | Azure |
|---|---|---|
| **Admin** | wordt bij het starten aangemaakt met `ADMIN_EMAIL`/`ADMIN_PASSWORD` uit `.env` | wordt aangemaakt met `Seed__AdminEmail` en het secret `admin-password` |
| **Gast** | registreer via **Registreren** op de site | idem |
| **Editor** | registreer eerst als Gast, zet e-mailadres en `Editor` in `scripts/ken-rol-toe.sql` en voer uit (zie hieronder) | registreer eerst als Gast, voer `scripts/ken-rol-toe.sql` uit in de portal: database `ByteForgeDb` → **Query editor** |

Het script lokaal uitvoeren in de databasecontainer (PowerShell, vanuit de root van de repository):

```powershell
Get-Content scripts\ken-rol-toe.sql | docker compose exec -T db /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "<SA_PASSWORD uit .env>" -d ByteForgeDb
```

Log daarna opnieuw in: de rollen staan in het cookie.

### Data blijft bestaan als de containers vervangen worden

1. Log in als Admin (gegevens uit `.env`) en maak een project aan, bijvoorbeeld **"Volumetest"**.
2. Vervang alle containers, maar houd het volume:
   ```powershell
   docker compose down          # LET OP: zonder -v, anders verwijder je het volume
   docker compose up -d --build --force-recreate
   docker volume ls             # ..._sqldata staat er nog
   ```
3. Open http://localhost:8080/projects: **"Volumetest"** staat er nog. *(screenshot)*

## GitHub Actions

`.github/workflows/deploy.yml` start bij een push naar `main` of handmatig (**Actions → Run workflow**).

1. **checks**: `dotnet test portfoliositeapi.sln` (de bestaande backendtests) en `npm ci && npm run build` (de React-productiebuild).
2. **deploy** draait alleen als **checks** geslaagd is (`needs: checks`) en alleen vanaf `main`:
   - bouwt de images `byteforge-api` en `byteforge-web` met de commit-SHA als tag;
   - pusht ze naar Azure Container Registry;
   - werkt beide Container Apps bij met `az containerapp update`.

Faalt een test of de build, dan wordt er niets gepubliceerd. Het testproject komt niet in een image:
de API-image wordt gebouwd vanuit de map `portfoliositeapi/`.

### Opnieuw publiceren

1. Maak je wijziging op een branch en test lokaal (`dotnet test`, `npm run build`, eventueel `docker compose up -d --build`).
2. Merge naar `main` (of push naar `main`). De workflow start vanzelf. Handmatig kan ook: **Actions → Test, build en deploy naar Azure → Run workflow** op `main`.
3. Volg de run onder **Actions**. Na *Container Apps bijwerken* staat de nieuwe versie online; de laatste stap toont de URL.
4. Bevat de wijziging een nieuwe EF Core-migratie? Pas die dan eerst toe op Azure (zie *Migraties toepassen*).
5. Na een publicatie moet je opnieuw inloggen: de nieuwe API-container heeft nieuwe sleutels voor de cookies.

Terug naar een vorige versie: `az containerapp update -n byteforge-web -g rg-byteforge --image <acr>.azurecr.io/byteforge-web:<oudere-commit-sha>` (en hetzelfde voor `byteforge-api`).

## Azure

De eenmalige opzet staat in **[docs/AZURE_STAPPEN.md](docs/AZURE_STAPPEN.md)**: Container Registry,
Azure SQL Database, Container Apps en het GitHub-secret. Het databaseschema maak je eenmalig handmatig aan met:

```powershell
dotnet ef database update --project portfoliositeapi --connection "<Azure SQL connection string>"
```

De Azure-database begint leeg, met nieuwe testgegevens.

### Configuratie en geheimen

Er staat geen wachtwoord of connection string voor Azure in de repository.

| Instelling | Lokaal (Compose) | Azure |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | `.env` → `compose.yaml` | Container Apps-secret `db-conn` |
| `Seed__AdminPassword` | `.env` | Container Apps-secret `admin-password` |
| `BACKEND_URL` (nginx) | `http://api:8080` | `https://<fqdn van byteforge-api>` |
| Azure-inlog voor de workflow | – | managed identity via OIDC; GitHub-secrets `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` (geen wachtwoord) |

## Beveiliging

- **HTTPS**: de Container Apps-ingress heeft een certificaat en stuurt HTTP door naar HTTPS. De API leest
  `X-Forwarded-Proto` (`UseForwardedHeaders`), weet zo dat het verzoek via HTTPS kwam, en stuurt HSTS mee.
- **Cookies**: `portfolio.auth` is `HttpOnly`, `Secure` en `SameSite=Strict`.
- **CSRF**: de API controleert bij elke POST, PUT, PATCH en DELETE met ASP.NET Core Antiforgery
  of de header `X-XSRF-TOKEN` past bij het HttpOnly-cookie `portfolio.csrf` (middleware in `Program.cs`).
  React haalt het token op via `GET /api/antiforgery/token`, houdt het in het geheugen en vraagt na login
  en logout een nieuw token aan (`frontend/src/api/client.js`). Zonder geldig token antwoordt de API met 400
  (zie `portfoliositeapi.Tests/Integration/CsrfTests.cs`).
- **Rollen**: iedereen kan lezen, een nieuw account krijgt de rol Gast, en alleen Editor en Admin mogen schrijven.
  De API controleert dit zelf met `.RequireAuthorization(Policies.Editor)`.

## Online gecontroleerd

| Controle | Resultaat |
|---|---|
| Lijst projecten en blogposts | ✅ *(screenshot)* |
| Detailpagina, ook rechtstreeks openen en verversen (F5) op `/projects/1` | ✅ |
| Registreren → rol Gast, schrijven geeft 403 | ✅ |
| Inloggen en uitloggen | ✅ |
| Editor/Admin: aanmaken, wijzigen, verwijderen | ✅ |
| Cookies `Secure` + `HttpOnly` (DevTools → Application → Cookies) | ✅ |
| Kleine wijziging (footertekst) via de workflow gepubliceerd | ✅ *(screenshot + link naar de workflow-run)* |
| Project dat vóór die update is aangemaakt, bestaat nog | ✅ *(screenshot)* |

