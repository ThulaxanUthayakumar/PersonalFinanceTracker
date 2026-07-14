#!/usr/bin/env bash
set -euo pipefail
: "${PFT_DESIGN_TIME_CONNECTION:?Set PFT_DESIGN_TIME_CONNECTION to the SQL Server connection string before running this script.}"
dotnet tool restore 2>/dev/null || true
dotnet ef migrations add "${1:-InitialCreate}" \
  --project backend/src/PersonalFinanceTracker.Persistence/PersonalFinanceTracker.Persistence.csproj \
  --startup-project backend/src/PersonalFinanceTracker.Api/PersonalFinanceTracker.Api.csproj \
  --context PersonalFinanceTracker.Persistence.Persistence.ApplicationDbContext
