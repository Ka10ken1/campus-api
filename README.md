# Campus API

Backend for Campus, an app that helps university students find people who study the same thing, then study with them. The [mobile app](https://github.com/Ka10ken1/campus-mobile) is written in Flutter.

## Features

- **Accounts:** Google sign-in, rotating refresh tokens, university email verification
- **Discovery:** students ranked by field, degree level, start year, distance, interests and skills, with a map view
- **Connections and chat:** requests, blocking, direct and group messages, reactions, attachments, real-time updates over SignalR
- **Studying:** study plans with topics, practice questions and progress, study sessions with invitations, a calendar with reminders
- **Moderation:** user reports, suspensions, admin endpoints
- **Service tiers:** per-tier feature limits and quotas, granted by an admin

## Tech stack

.NET 10, ASP.NET Core, Entity Framework Core, PostgreSQL with PostGIS, MassTransit on RabbitMQ with a transactional outbox, Hangfire, S3-compatible file storage, Firebase Cloud Messaging, OpenTelemetry with Grafana, Loki, Tempo and Prometheus.

## Project layout

| Project | Contents |
|---|---|
| `src/CampusApi.Api` | HTTP API and SignalR hub, organised by feature, one handler per command or query |
| `src/CampusApi.Worker` | Message consumers and scheduled jobs: email, push notifications, reminders, cleanup |
| `src/CampusApi.Data` | Entities, configurations, migrations and seed data |
| `src/CampusApi.Messaging` | Message contracts and RabbitMQ setup |
| `src/CampusApi.Storage` | File storage |
| `src/CampusApi.Observability` | Logs, traces and metrics |
| `tests` | Unit and integration tests |

## Run with Docker

1. Copy `.env.example` to `.env` and fill it in.
2. Create the files listed at the top of `.env.example` in `./secrets/`, and `chmod 600` them.
3. Start everything:

```bash
docker compose up --build
```

Migrations are applied before the API starts. The API listens on `http://127.0.0.1:8080` and expects a reverse proxy in front of it for TLS.

To add monitoring, with Grafana on `http://127.0.0.1:3000`:

```bash
docker compose -f docker-compose.yml -f docker-compose.observability.yml up --build
```

This also needs `alert-smtp-password` and `grafana-admin-password` in `./secrets/`, and your own addresses in `observability/alertmanager/alertmanager.yml`.

## Run locally

You need the .NET 10 SDK, PostgreSQL with PostGIS, RabbitMQ and an S3-compatible store.

The API and the worker share one set of user secrets:

```bash
set_secret() { dotnet user-secrets set "$1" "$2" --project src/CampusApi.Api; }

set_secret "ConnectionStrings:Default" "Host=localhost;Database=campus;Username=<user>;Password=<password>"
set_secret "Jwt:SigningKey" "$(openssl rand -base64 48)"
set_secret "Google:ClientIds:0" "<google-client-id>"
set_secret "RabbitMq:Host" "localhost"
set_secret "FileStorage:Endpoint" "<s3-endpoint>"
set_secret "FileStorage:AccessKeyId" "<key-id>"
set_secret "FileStorage:SecretAccessKey" "<secret>"
set_secret "FileStorage:PublicUrlTemplate" "<public-url>/{key}"
set_secret "Email:Host" "<smtp-host>"
set_secret "Email:FromAddress" "<sender-address>"
```

Then apply the migrations and start both processes:

```bash
dotnet tool install --global dotnet-ef
dotnet ef database update --project src/CampusApi.Data --startup-project src/CampusApi.Api

dotnet run --project src/CampusApi.Api      # http://localhost:5070
dotnet run --project src/CampusApi.Worker   # in a second terminal
```

In development, Swagger UI is at `/swagger` and the Hangfire dashboard at `/hangfire`.

## Tests

```bash
dotnet test tests/CampusApi.UnitTests
dotnet test tests/CampusApi.IntegrationTests   # needs Docker
```

The placeholder check for the privacy policy and terms of service is skipped. Fill in the placeholders and re-enable it before launch.

## Database migrations

After changing entities, configurations or seed data:

```bash
dotnet ef migrations add <Name> \
  --project src/CampusApi.Data \
  --startup-project src/CampusApi.Api \
  --output-dir Migrations
```

Review the generated files, then run `database update` as above. Seed data uses fixed IDs, so don't change existing ones.
