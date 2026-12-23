# Database Migrations

Every module owns its schema and its migrations. This page covers how migrations are organized, how
to add one, and how they get applied.

## Structure

Each module has an abstract `{Module}DbContext` with the shared model and one derived type per
database:

| Type | Purpose |
|---|---|
| `{Module}DbContext` | The model both databases share. The rest of the module depends on this type only. |
| `{Module}SqliteDbContext` | What only SQLite needs, and the SQLite migrations. |
| `{Module}NpgsqlDbContext` | What only PostgreSQL needs, and the PostgreSQL migrations. |

The migrations live next to the contexts in `Persistence/Migrations/Sqlite` and
`Persistence/Migrations/Npgsql`. The three modules share one database, so each keeps a migration
history of its own: `"{Module}"."__EFMigrationsHistory"` on PostgreSQL and
`__EFMigrationsHistory_{Module}` on SQLite, which has no schemas.

## Adding a migration

A model change needs **two** migrations, one per database. Run from the repository root:

```bash
dotnet tool restore

dotnet ef migrations add AddArticleSubtitle --context ArticlesSqliteDbContext \
  -p backend/Modules/Articles/Infrastructure -s backend/Modules/Articles/Infrastructure \
  -o Persistence/Migrations/Sqlite

dotnet ef migrations add AddArticleSubtitle --context ArticlesNpgsqlDbContext \
  -p backend/Modules/Articles/Infrastructure -s backend/Modules/Articles/Infrastructure \
  -o Persistence/Migrations/Npgsql
```

| Module | Project (`-p` and `-s`) | Output directory (`-o`) |
|---|---|---|
| Identity | `backend/Modules/Identity/Infrastructure` | `Persistence/Migrations/{Sqlite,Npgsql}` |
| Tags | `backend/Modules/Tags/Core` | `Infrastructure/Persistence/Migrations/{Sqlite,Npgsql}` |
| Articles | `backend/Modules/Articles/Infrastructure` | `Persistence/Migrations/{Sqlite,Npgsql}` |

No database has to be running. Review the generated files and commit them with the model change. CI
fails when a model has changes without a migration.

## How migrations are applied

| Setup | What applies them |
|---|---|
| API only, SQLite | The API itself, on startup. |
| Aspire, local | One resource per module (`identity-migrations`, ...) runs `dotnet ef database update`. |
| Aspire, published | One container per module runs an EF Core migration bundle. |
| API only, PostgreSQL | You, by hand - see [below](#postgresql-without-aspire). |

On PostgreSQL the API never migrates. The AppHost starts it only after all migrations have
succeeded, and the API refuses to start while migrations are pending.

`aspire publish` writes a Docker Compose file, a Dockerfile per module and the bundles in
`efmigrations/` to `backend/Host/AppHost/aspire-output/`, which Git ignores. From there, a bundle can
also be run by hand:

```bash
./efmigrations/articles-migrations --connection "$CONNECTION_STRING"
```

This relies on `Aspire.Hosting.EntityFrameworkCore`, which is still a preview package. Keep its
version in step with the other Aspire packages.

### PostgreSQL without Aspire

Apply the migrations of all three modules before starting the API, and again whenever it reports
pending migrations. Run from the repository root:

```bash
CONNECTION_STRING="Host=localhost;Database=conduit-db;Username=postgres;Password=<password>"

dotnet tool restore

dotnet ef database update --context IdentityNpgsqlDbContext --connection "$CONNECTION_STRING" \
  -p backend/Modules/Identity/Infrastructure -s backend/Modules/Identity/Infrastructure

dotnet ef database update --context TagsNpgsqlDbContext --connection "$CONNECTION_STRING" \
  -p backend/Modules/Tags/Core -s backend/Modules/Tags/Core

dotnet ef database update --context ArticlesNpgsqlDbContext --connection "$CONNECTION_STRING" \
  -p backend/Modules/Articles/Infrastructure -s backend/Modules/Articles/Infrastructure
```

Then start the API against the same database. `env` is needed because the shell does not allow a
hyphen in a variable name:

```bash
env DATABASE_PROVIDER=postgresql "ConnectionStrings__conduit-db=$CONNECTION_STRING" \
  dotnet run --project backend/Host/WebApi/Conduit.Host.WebApi.csproj
```

## Databases created before migrations existed

Such a database has the tables but no migration history, so the first migration fails with
"already exists". Development databases are simply recreated:

- SQLite: delete `realworld.db`.
- Aspire: stop the AppHost and delete the data volume of the `postgres` resource
  (`docker volume ls`, then `docker volume rm <name>`).
