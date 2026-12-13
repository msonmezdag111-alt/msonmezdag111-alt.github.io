# Backend-image voor de ASP.NET Core-API.
# Build context is de map portfoliositeapi/, dus het testproject (portfoliositeapi.Tests)
# zit er niet in en wordt niet gedeployed.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Eerst alleen het projectbestand: 'restore' blijft in de cache zolang de packages niet veranderen.
COPY portfoliositeapi.csproj ./
RUN dotnet restore portfoliositeapi.csproj

COPY . ./
RUN dotnet publish portfoliositeapi.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

# Binnen de container luistert de API op HTTP-poort 8080.
# HTTPS wordt afgehandeld door Azure Container Apps (ingress met certificaat).
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Niet als root draaien
USER $APP_UID
ENTRYPOINT ["dotnet", "portfoliositeapi.dll"]
