# Database Migrations

Every module owns its schema, its migrations and its migration history.

## Structure

| Type | Contains |
|---|---|
| `{Module}DbContext` | The shared model. The rest of the module uses only this type. |
| `{Module}SqliteDbContext` | SQLite specifics |
| `{Module}NpgsqlDbContext` | PostgreSQL specifics |

The migrations are in `Persistence/Migrations/Sqlite` and `Persistence/Migrations/Npgsql`.

## Adding a migration

Every model change needs **two** migrations, one per database. No database has to be running. Run
from the repository root:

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

CI fails if a migration is missing.

## Applying migrations

| Setup | What applies them |
|---|---|
| API only, SQLite | The API, on startup |
| API only, PostgreSQL | You, [by hand](#postgresql-without-aspire) |
| Aspire, local | Aspire, before it starts the API |
| Aspire, published | One container per module, before the API starts |

On PostgreSQL, the API refuses to start while migrations are pending.

`aspire publish` writes its output to `backend/Host/AppHost/aspire-output/`. It uses the preview
package `Aspire.Hosting.EntityFrameworkCore`; keep its version in step with the other Aspire packages.

### PostgreSQL without Aspire

Run from the repository root:

```bash
CONNECTION_STRING="Host=localhost;Database=conduit-db;Username=postgres;Password=<password>"

dotnet tool restore

dotnet ef database update --context IdentityNpgsqlDbContext --connection "$CONNECTION_STRING" \
  -p backend/Modules/Identity/Infrastructure -s backend/Modules/Identity/Infrastructure

dotnet ef database update --context TagsNpgsqlDbContext --connection "$CONNECTION_STRING" \
  -p backend/Modules/Tags/Core -s backend/Modules/Tags/Core

dotnet ef database update --context ArticlesNpgsqlDbContext --connection "$CONNECTION_STRING" \
  -p backend/Modules/Articles/Infrastructure -s backend/Modules/Articles/Infrastructure

env DATABASE_PROVIDER=postgresql "ConnectionStrings__conduit-db=$CONNECTION_STRING" \
  dotnet run --project backend/Host/WebApi/Conduit.Host.WebApi.csproj
```
