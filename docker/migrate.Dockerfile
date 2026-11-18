FROM mcr.microsoft.com/dotnet/sdk:10.0
WORKDIR /repo

RUN dotnet tool install --global dotnet-ef --version 10.0.*
ENV PATH="${PATH}:/root/.dotnet/tools"

COPY src/CampusApi.Api/CampusApi.Api.csproj src/CampusApi.Api/
COPY src/CampusApi.Data/CampusApi.Data.csproj src/CampusApi.Data/
COPY src/CampusApi.Messaging/CampusApi.Messaging.csproj src/CampusApi.Messaging/
COPY src/CampusApi.Observability/CampusApi.Observability.csproj src/CampusApi.Observability/
COPY src/CampusApi.Storage/CampusApi.Storage.csproj src/CampusApi.Storage/
RUN dotnet restore src/CampusApi.Api/CampusApi.Api.csproj

COPY src/CampusApi.Api src/CampusApi.Api
COPY src/CampusApi.Data src/CampusApi.Data
COPY src/CampusApi.Messaging src/CampusApi.Messaging
COPY src/CampusApi.Observability src/CampusApi.Observability
COPY src/CampusApi.Storage src/CampusApi.Storage
RUN dotnet build src/CampusApi.Api/CampusApi.Api.csproj -c Release --no-restore

ENTRYPOINT ["dotnet", "ef", "database", "update", "--no-build", "--configuration", "Release", "--project", "src/CampusApi.Data", "--startup-project", "src/CampusApi.Api"]
