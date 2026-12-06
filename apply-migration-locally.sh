#!/usr/bin/env bash
set -euo pipefail

set -a
source .env.local
set +a

docker run -d --rm \
  --name temp-pg \
  -e POSTGRES_DB="$POSTGRES_DB" \
  -e POSTGRES_USER="$POSTGRES_USER" \
  -e POSTGRES_PASSWORD="$POSTGRES_PASSWORD" \
  -p 5432:5432 \
  -v event-sales-dashboard-local_postgres_prod_data:/var/lib/postgresql/data \
  postgres:17-alpine

trap 'docker stop temp-pg' EXIT

until docker exec temp-pg pg_isready -U "$POSTGRES_USER" -d "$POSTGRES_DB" >/dev/null 2>&1; do
  sleep 1
done

Database__ConnectionString="Host=localhost;Port=5432;Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD}" \
dotnet ef database update \
  --project ./src/EventSalesDashboard.Infrastructure/EventSalesDashboard.Infrastructure.csproj \
  --startup-project ./src/EventSalesDashboard.Api/EventSalesDashboard.Api.csproj
