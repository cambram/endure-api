#!/bin/sh
set -e

if [ -n "$PGHOST" ]; then
  export ConnectionStrings__DefaultConnection="Host=$PGHOST;Port=${PGPORT:-5432};Database=$PGDATABASE;Username=$PGUSER;Password=$PGPASSWORD"
fi

if [ "$1" = "migrate" ]; then
  exec /app/efbundle --connection "$ConnectionStrings__DefaultConnection"
fi

exec dotnet /app/Endure.Api.dll
