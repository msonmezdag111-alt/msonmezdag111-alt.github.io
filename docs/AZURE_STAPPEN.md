# Azure-stappen (eenmalig)

Met deze stappen maak je eenmalig alle Azure-onderdelen aan. Daarna werkt de GitHub Actions-workflow
(`.github/workflows/deploy.yml`) ze bij elke publicatie automatisch bij.

| Onderdeel | Azure-dienst | Naam in deze stappen |
|---|---|---|
| Images | Azure Container Registry | `$ACR` |
| Database | Azure SQL Database (beheerd, past bij SQL Server en de EF Core-provider `UseSqlServer`) | `ByteForgeDb` op server `$SQL` |
| API | Azure Container Apps | `byteforge-api` |
| Frontend (nginx + React) | Azure Container Apps | `byteforge-web` |

Voer de commando's uit in **Azure Cloud Shell (Bash)** of lokaal met de Azure CLI na `az login`.
In PowerShell werken de variabelen anders. Gebruik daar `$RG = "rg-byteforge"` en zet een backtick (`` ` ``) in plaats van `\` aan het eind van een regel.

## 0. Variabelen

```bash
RG=rg-byteforge
LOC=swedencentral                  # Azure for Students: kies een regio die je abonnement toestaat
ACR=byteforgeacr$RANDOM            # wereldwijd uniek, alleen kleine letters en cijfers
SQL=byteforge-sql-$RANDOM          # naam van de logische SQL-server, ook uniek
SQL_ADMIN=byteforgeadmin
SQL_PASSWORD='Kies-Een-Sterk-Wachtwoord-1'
DB=ByteForgeDb
ENV=byteforge-env
API_APP=byteforge-api
WEB_APP=byteforge-web
ADMIN_EMAIL=admin@byteforge.nl
ADMIN_PASSWORD='Kies-Een-Ander-Wachtwoord-2'

echo "ACR=$ACR SQL=$SQL"           # noteer deze; ACR_NAME komt ook in deploy.yml
```

## 1. Resourcegroep en Container Registry

```bash
az group create -n $RG -l $LOC
az acr create -n $ACR -g $RG --sku Basic
```

## 2. Azure SQL Database

Eerst de logische server, met toegang voor Azure-diensten (zoals Container Apps):

```bash
az sql server create -g $RG -n $SQL -l $LOC \
  --admin-user $SQL_ADMIN --admin-password "$SQL_PASSWORD"

az sql server firewall-rule create -g $RG -s $SQL \
  -n AllowAzureServices --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0
```

Daarna de database, met de **gratis aanbieding**. Dat gaat het makkelijkst in de portal:

1. Ga naar **SQL databases → Create** (of open https://aka.ms/azuresqlhub en kies *Start free*).
2. Kies resourcegroep `rg-byteforge`, databasenaam **`ByteForgeDb`** en de server die je net hebt gemaakt.
3. Laat de banner *Free offer applied* staan. Kies bij *Behavior when free limit reached* **Auto-pause the database until next month**.
4. **Review + create**.

> De gratis database pauzeert na een tijdje zonder verkeer. Het eerste verzoek daarna kan
> enkele seconden duren. `EnableRetryOnFailure` in `Program.cs` vangt dat op.

Connection string. Die sla je alleen als secret op en zet je nergens in de repository:

```bash
DB_CONN="Server=tcp:$SQL.database.windows.net,1433;Initial Catalog=$DB;User ID=$SQL_ADMIN;Password=$SQL_PASSWORD;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;"
```

## 3. Schema aanmaken met EF Core-migraties (eenmalig, handmatig)

Geef je eigen IP-adres tijdelijk toegang (of kies in de portal bij de SQL-server
**Networking → Add your client IPv4 address**) en voer vanaf je **eigen laptop** in de root van de repository uit:

```bash
MY_IP=$(curl -s https://api.ipify.org)
az sql server firewall-rule create -g $RG -s $SQL -n mijn-laptop --start-ip-address $MY_IP --end-ip-address $MY_IP

dotnet tool install --global dotnet-ef        # als je dit nog niet hebt
dotnet ef database update --project portfoliositeapi --connection "$DB_CONN"

az sql server firewall-rule delete -g $RG -s $SQL -n mijn-laptop
```

Dit maakt de tabellen `Projects`, `Blogposts`, de Identity-tabellen en de rollen Gast, Editor en Admin aan.
Komt er later een nieuwe migratie bij, dan herhaal je deze stap **vóór** je de nieuwe versie publiceert.

## 4. Eerste images in de registry

`az acr build` (ACR Tasks) is op studentenabonnementen vaak uitgeschakeld (`TasksOperationsNotAllowed`).
Bouw de eerste images daarom lokaal met Docker Desktop en push ze.

Token ophalen in de Cloud Shell (3 uur geldig, niet delen):

```bash
az acr login -n $ACR --expose-token --query accessToken -o tsv
```

Op je laptop, in de root van de repository:

```powershell
docker login <acr>.azurecr.io -u 00000000-0000-0000-0000-000000000000 -p <token>
docker build -t <acr>.azurecr.io/byteforge-api:init portfoliositeapi
docker push <acr>.azurecr.io/byteforge-api:init
docker build -t <acr>.azurecr.io/byteforge-web:init frontend
docker push <acr>.azurecr.io/byteforge-web:init
```

Latere publicaties bouwt de workflow zelf met `docker build` en `docker push` op een GitHub-runner.

## 5. Container Apps

```bash
az containerapp env create -n $ENV -g $RG -l $LOC

# API: geheimen als secret, en in de omgevingsvariabelen alleen een verwijzing (secretref:).
az containerapp create -n $API_APP -g $RG --environment $ENV \
  --image $ACR.azurecr.io/byteforge-api:init \
  --registry-server $ACR.azurecr.io --registry-identity system \
  --target-port 8080 --ingress external \
  --cpu 0.25 --memory 0.5Gi --min-replicas 1 --max-replicas 1 \
  --secrets db-conn="$DB_CONN" admin-password="$ADMIN_PASSWORD" \
  --env-vars ASPNETCORE_ENVIRONMENT=Production \
             ConnectionStrings__DefaultConnection=secretref:db-conn \
             Seed__AdminEmail=$ADMIN_EMAIL \
             Seed__AdminPassword=secretref:admin-password

API_FQDN=$(az containerapp show -n $API_APP -g $RG --query properties.configuration.ingress.fqdn -o tsv)

# Frontend: nginx stuurt /api door naar de API via HTTPS.
az containerapp create -n $WEB_APP -g $RG --environment $ENV \
  --image $ACR.azurecr.io/byteforge-web:init \
  --registry-server $ACR.azurecr.io --registry-identity system \
  --target-port 80 --ingress external \
  --cpu 0.25 --memory 0.5Gi --min-replicas 0 --max-replicas 1 \
  --env-vars BACKEND_URL=https://$API_FQDN

echo "Website: https://$(az containerapp show -n $WEB_APP -g $RG --query properties.configuration.ingress.fqdn -o tsv)"
```

Over de keuzes:

- **HTTPS**: Container Apps levert het certificaat. HTTP wordt automatisch doorgestuurd naar HTTPS (`allowInsecure` staat standaard uit).
- **Eén API-replica** (`--min-replicas 1 --max-replicas 1`): de sleutels waarmee ASP.NET Core cookies versleutelt,
  staan in het geheugen van de container. Bij een nieuwe container (na een publicatie of na schalen naar 0)
  moet je opnieuw inloggen. Dat mag volgens de opdracht. Met één vaste replica gebeurt het alleen bij een publicatie.
  Dit kost een paar euro per maand aan tegoed. Wil je dat niet, zet dan `--min-replicas 0`. Dan moet je ook na een stille periode opnieuw inloggen.
- **Admin-account**: bij de eerste start maakt de API `Seed__AdminEmail` aan met het wachtwoord uit het secret.
- **Editor-account**: registreer op de site (je wordt Gast). Open daarna in de portal de database `ByteForgeDb` →
  **Query editor**, log in met `$SQL_ADMIN` en voer `scripts/ken-rol-toe.sql` uit met jouw e-mailadres en `Editor`.
  Log daarna opnieuw in op de site.

## 6. GitHub koppelen (managed identity + OIDC)

Een schoolaccount mag vaak geen app-registratie maken (`az ad sp create-for-rbac` geeft *Insufficient privileges*).
Een user-assigned managed identity is een gewone Azure-resource en werkt wel. GitHub logt ermee in via OIDC:
er staat dan geen wachtwoord of sleutel in GitHub.

```bash
az identity create -n gh-byteforge-deploy -g $RG -l $LOC -o none
PRINCIPAL_ID=$(az identity show -n gh-byteforge-deploy -g $RG --query principalId -o tsv)
az role assignment create --assignee-object-id $PRINCIPAL_ID --assignee-principal-type ServicePrincipal \
  --role Contributor --scope $(az group show -n $RG --query id -o tsv) -o none
az identity federated-credential create --name github-main --identity-name gh-byteforge-deploy -g $RG \
  --issuer https://token.actions.githubusercontent.com \
  --subject repo:msonmezdag111-alt/msonmezdag111-alt.github.io:ref:refs/heads/main \
  --audiences api://AzureADTokenExchange -o none

echo "AZURE_CLIENT_ID=$(az identity show -n gh-byteforge-deploy -g $RG --query clientId -o tsv)"
echo "AZURE_TENANT_ID=$(az account show --query tenantId -o tsv)"
echo "AZURE_SUBSCRIPTION_ID=$(az account show --query id -o tsv)"
```

Zet de drie waarden in GitHub: **Settings → Secrets and variables → Actions → New repository secret**,
met precies die namen. Alleen runs vanaf `main` mogen inloggen (de `--subject` hierboven).

## 7. Opruimen na de beoordeling

```bash
az group delete -n $RG --yes
```
