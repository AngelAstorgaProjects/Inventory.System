#!/usr/bin/env bash
# Performance test (RNF-007) with the Release API and a temporary database that is deleted at the end.
# Connection: PGHOST, PGPORT, PGUSER, PGPASSWORD. The tables are copied, without data, from SCHEMA_DATABASE.
set -euo pipefail

SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
: "${PGPASSWORD:?Set PGPASSWORD}"
export PGHOST=${PGHOST:-localhost} PGPORT=${PGPORT:-5432} PGUSER=${PGUSER:-postgres}
SCHEMA_DATABASE=${SCHEMA_DATABASE:-inventory_system_test}
DATABASE="inventory_system_perf_$$"
URL=http://127.0.0.1:${API_PORT:-5490}
WORK=$(mktemp -d)
CREATED= API_PID=
cleanup() {
  if [[ -n "$API_PID" ]]; then kill "$API_PID" 2> /dev/null || true; wait "$API_PID" 2> /dev/null || true; fi
  [[ -z "$CREATED" ]] || dropdb --if-exists --force "$DATABASE"
  rm -rf -- "$WORK"
}
trap cleanup EXIT

curl --silent --output /dev/null "$URL" && { echo "Port in use: $URL" >&2; exit 1; }
dotnet publish "$SCRIPT_DIR/../Inventory.System.Api" --configuration Release --artifacts-path "$WORK/artifacts" --output "$WORK/api" --verbosity quiet

createdb --template=template0 "$DATABASE"
CREATED=1
pg_dump --schema-only --no-owner --no-acl "$SCHEMA_DATABASE" | psql --dbname="$DATABASE" --no-psqlrc --quiet --set=ON_ERROR_STOP=1 > /dev/null
psql --dbname="$DATABASE" --no-psqlrc --quiet --set=ON_ERROR_STOP=1 < "$SCRIPT_DIR/seed.sql"

# Every service outside the database stays off, whatever the local settings hold
cd "$WORK"
ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=$URL \
  ConnectionStrings__DefaultConnection="Host=$PGHOST;Port=$PGPORT;Database=$DATABASE;Username=$PGUSER;Password=$PGPASSWORD" \
  Jwt__Issuer=perf Jwt__Audience=perf Jwt__SigningKey=$(openssl rand -hex 32) Auth__AllowedOrigins__0=http://localhost:5173 \
  Push__PublicKey= Push__PrivateKey= Push__Subject= OTEL_EXPORTER_OTLP_ENDPOINT= \
  dotnet api/Inventory.System.Api.dll > api.log 2>&1 &
API_PID=$!
for _ in {1..30}; do
  if curl --silent --output /dev/null "$URL"; then break; fi
  kill -0 "$API_PID" 2> /dev/null || { cat api.log >&2; exit 1; }
  sleep 1
done

node "$(cygpath -m "$SCRIPT_DIR/load.mjs" 2> /dev/null || echo "$SCRIPT_DIR/load.mjs")" "$URL" || { grep -A5 'Unhandled exception' api.log | head -20 >&2 || true; exit 1; }
