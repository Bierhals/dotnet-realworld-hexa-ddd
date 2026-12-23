#!/usr/bin/env bash
# Applies the migrations of all modules.
#
# SQLite (the API's default database): scripts/migrate-database.sh
# PostgreSQL:                          scripts/migrate-database.sh "<connection string>"
set -euo pipefail

cd "$(dirname "$0")/.."

if [[ $# -eq 0 ]]; then
  provider=Sqlite
  # Absolute, because dotnet ef resolves relative paths against another directory.
  connection_string="Filename=$PWD/backend/Host/WebApi/realworld.db"
else
  provider=Npgsql
  connection_string=$1
fi

migrate() {
  echo "Migrating $1 ($provider)"
  dotnet ef database update --context "$1${provider}DbContext" --connection "$connection_string" \
    --project "$2" --startup-project "$2"
}

dotnet tool restore
migrate Identity backend/Modules/Identity/Infrastructure
migrate Tags backend/Modules/Tags/Core
migrate Articles backend/Modules/Articles/Infrastructure
