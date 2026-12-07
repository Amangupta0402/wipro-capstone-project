#!/usr/bin/env bash
# Usage: ./scripts/add-migration.sh InitialCreate
# Requires: dotnet tool install --global dotnet-ef
set -euo pipefail
NAME="${1:?Migration name required}"
dotnet ef migrations add "$NAME" \
  --project src/EventManagement.Infrastructure \
  --startup-project src/EventManagement.Api \
  --output-dir Persistence/Migrations
