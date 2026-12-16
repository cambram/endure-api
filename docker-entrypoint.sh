#!/bin/sh
set -e

if [ -n "$PGHOST" ]; then
  export ConnectionStrings__DefaultConnection="Host=$PGHOST;Port=${PGPORT:-5432};Database=$PGDATABASE;Username=$PGUSER;Password=$PGPASSWORD"
fi

/app/efbundle --connection "$ConnectionStrings__DefaultConnection"

if [ "$1" = "migrate" ]; then
  exit 0
fi

exec dotnet /app/Endure.Api.dll
