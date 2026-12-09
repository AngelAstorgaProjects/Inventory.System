#!/usr/bin/env bash
# Backs up PGDATABASE, restores it in a temporary database and compares both. Nothing may write to PGDATABASE meanwhile.
# Same connection variables as backup.sh; the user must be able to create databases.
set -euo pipefail

SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
: "${PGDATABASE:?Set PGDATABASE}"
RESTORED="${PGDATABASE}_restore_$$"
WORK=$(mktemp -d)
CREATED=
cleanup() {
  [[ -z "$CREATED" ]] || dropdb --if-exists "$RESTORED"
  rm -rf -- "$WORK"
}
trap cleanup EXIT

# Rows and content hash of every table, plus sequences, functions, indexes, constraints and triggers
snapshot() {
  psql --dbname="$1" --no-psqlrc --quiet --tuples-only --no-align --set=ON_ERROR_STOP=1 <<'SQL'
SELECT format('SELECT %L, count(*) || '' rows'', md5(coalesce(string_agg(t::text, E''\n'' ORDER BY t::text), '''')) FROM %I.%I t',
              'table ' || tablename, schemaname, tablename)
FROM pg_tables WHERE schemaname = 'public' ORDER BY tablename
\gexec
SELECT 'sequence ' || sequencename, coalesce(last_value::text, 'unused') FROM pg_sequences WHERE schemaname = 'public' ORDER BY 1;
SELECT 'functions', count(*), md5(string_agg(pg_get_functiondef(oid), '' ORDER BY oid::regprocedure::text))
FROM pg_proc WHERE pronamespace = 'public'::regnamespace AND prokind IN ('f', 'p');
SELECT 'indexes', count(*), md5(string_agg(indexdef, '' ORDER BY indexname)) FROM pg_indexes WHERE schemaname = 'public';
SELECT 'constraints', count(*), md5(string_agg(conname || pg_get_constraintdef(oid), '' ORDER BY conrelid::regclass::text, conname))
FROM pg_constraint WHERE connamespace = 'public'::regnamespace;
SELECT 'triggers', count(*), md5(string_agg(pg_get_triggerdef(oid), '' ORDER BY tgname)) FROM pg_trigger WHERE NOT tgisinternal;
SQL
}

snapshot "$PGDATABASE" > "$WORK/original.txt"
SECONDS=0
FILE=$(bash "$SCRIPT_DIR/backup.sh" "$WORK")
echo "Backup: $(wc -c < "$FILE") bytes in ${SECONDS}s"

createdb --template=template0 "$RESTORED"
CREATED=1
SECONDS=0
pg_restore --exit-on-error --no-owner --no-acl --dbname="$RESTORED" "$FILE"
echo "Restore: ${SECONDS}s"

snapshot "$RESTORED" > "$WORK/restored.txt"
cat "$WORK/restored.txt"
if ! diff "$WORK/original.txt" "$WORK/restored.txt"; then
  echo 'FAILED: the restored database is different.' >&2
  exit 1
fi
echo 'PASSED: the restored database is identical.'
