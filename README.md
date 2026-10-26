## Campus Api
- dotnet app


Students are able to sign up, they can select their profession/pursuit/university it can be bachelor/master/phd
based on university location it will suggest people nearby to study same profession
they can also view other people with same profession from different universities setup meetings/have discussions/study plans/AI-helper
private/group messages ... usual business


of course this will be price based app not free
- what should be in service tier?
- which service tiers should we have?
-


## Database migrations

Migrations live in `src/CampusApi.Data/Migrations`. The `DbContext` is `CampusDbContext` (in `CampusApi.Data`) and the startup project is `CampusApi.Api`, so every command needs both `--project` and `--startup-project`. Run them from the repository root.

### Prerequisites
- EF Core CLI: `dotnet tool install --global dotnet-ef`
- PostgreSQL with the PostGIS extension available (the first migration runs `CREATE EXTENSION postgis`)
- Connection string in user-secrets:
  ```bash
  dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=campus;Username=<user>;Password=<password>" --project src/CampusApi.Api
  ```

### Add a migration
After changing entities, configurations or seed data:
```bash
dotnet ef migrations add <MigrationName> \
  --project src/CampusApi.Data \
  --startup-project src/CampusApi.Api \
  --output-dir Migrations
```
Review the generated files before applying them.

### Update the database (apply migrations)
Apply all pending migrations:
```bash
dotnet ef database update \
  --project src/CampusApi.Data \
  --startup-project src/CampusApi.Api
```
Update to (or roll back to) a specific migration:
```bash
dotnet ef database update <MigrationName> \
  --project src/CampusApi.Data \
  --startup-project src/CampusApi.Api
```
Use `database update 0` to revert every migration.

### Remove a migration
Removes the **last** migration. It only works if that migration has not been applied to the database:
```bash
dotnet ef migrations remove \
  --project src/CampusApi.Data \
  --startup-project src/CampusApi.Api
```
If it was already applied, roll the database back first, then remove it:
```bash
dotnet ef database update <PreviousMigrationName> \
  --project src/CampusApi.Data \
  --startup-project src/CampusApi.Api

dotnet ef migrations remove \
  --project src/CampusApi.Data \
  --startup-project src/CampusApi.Api
```

### Changing an existing migration
EF Core has no "edit migration" command.
- **Not applied yet:** remove it, change the model, and add it again.
- **Already applied (or shared with others):** don't rewrite it. Add a new migration on top.

### Other useful commands
```bash
# list migrations and whether they are applied
dotnet ef migrations list --project src/CampusApi.Data --startup-project src/CampusApi.Api

# generate a SQL script for all migrations
dotnet ef migrations script --project src/CampusApi.Data --startup-project src/CampusApi.Api -o migrations.sql
```

### Notes
- Seed data (universities, domains, fields of study) is defined with `HasData`. Its IDs are fixed GUIDs in `Seeding/`, so don't change them, or the next migration will delete and re-insert those rows.
- Changing seed data produces a new migration, so run `migrations add` after editing anything in `Seeding/`.
