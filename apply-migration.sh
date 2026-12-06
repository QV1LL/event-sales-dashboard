#!/usr/bin/env bash
set -euo pipefail

set -a
source .env
set +a

Database__ConnectionString="Host=${POSTGRES_HOST};Port=${POSTGRES_PORT};Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD};SSL Mode=Require;Trust Server Certificate=true;Max Auto Prepare=0;No Reset On Close=true" \
dotnet ef database update \
  --project ./src/EventSalesDashboard.Infrastructure/EventSalesDashboard.Infrastructure.csproj \
  --startup-project ./src/EventSalesDashboard.Api/EventSalesDashboard.Api.csproj
