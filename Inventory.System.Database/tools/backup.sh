#!/usr/bin/env bash
# Saves one compressed copy of the database and deletes copies older than 30 days (RNF-006).
# The connection comes from the standard variables PGHOST, PGPORT, PGUSER, PGPASSWORD, PGDATABASE and PGSSLMODE.
set -euo pipefail
umask 077 # the copy has emails and password hashes

(($# == 1)) || { echo 'Usage: PGDATABASE=name ./backup.sh DIRECTORY' >&2; exit 1; }
: "${PGDATABASE:?Set PGDATABASE}"

mkdir -p -- "$1"
FILE="$1/${PGDATABASE}_$(date -u +%Y%m%dT%H%M%SZ).dump"
trap 'rm -f -- "$FILE.partial"' EXIT

pg_dump --format=custom --no-owner --no-acl --file="$FILE.partial"
pg_restore --list "$FILE.partial" > /dev/null
mv -- "$FILE.partial" "$FILE"

# Only after a good copy, so a broken backup never removes the last ones
find "$1" -maxdepth 1 -name "${PGDATABASE}_*.dump" -mtime +30 -delete
echo "$FILE"
