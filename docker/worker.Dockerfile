FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

COPY src/CampusApi.Worker/CampusApi.Worker.csproj src/CampusApi.Worker/
COPY src/CampusApi.Data/CampusApi.Data.csproj src/CampusApi.Data/
COPY src/CampusApi.Messaging/CampusApi.Messaging.csproj src/CampusApi.Messaging/
COPY src/CampusApi.Observability/CampusApi.Observability.csproj src/CampusApi.Observability/
COPY src/CampusApi.Storage/CampusApi.Storage.csproj src/CampusApi.Storage/
RUN dotnet restore src/CampusApi.Worker/CampusApi.Worker.csproj

COPY src/CampusApi.Worker src/CampusApi.Worker
COPY src/CampusApi.Data src/CampusApi.Data
COPY src/CampusApi.Messaging src/CampusApi.Messaging
COPY src/CampusApi.Observability src/CampusApi.Observability
COPY src/CampusApi.Storage src/CampusApi.Storage
RUN dotnet publish src/CampusApi.Worker/CampusApi.Worker.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "CampusApi.Worker.dll"]
