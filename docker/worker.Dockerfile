FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

COPY src/CampusApi.Worker/CampusApi.Worker.csproj src/CampusApi.Worker/
COPY src/CampusApi.Data/CampusApi.Data.csproj src/CampusApi.Data/
COPY src/CampusApi.Messaging/CampusApi.Messaging.csproj src/CampusApi.Messaging/
RUN dotnet restore src/CampusApi.Worker/CampusApi.Worker.csproj

COPY src/CampusApi.Worker src/CampusApi.Worker
COPY src/CampusApi.Data src/CampusApi.Data
COPY src/CampusApi.Messaging src/CampusApi.Messaging
RUN dotnet publish src/CampusApi.Worker/CampusApi.Worker.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

USER $APP_UID
ENTRYPOINT ["dotnet", "CampusApi.Worker.dll"]
