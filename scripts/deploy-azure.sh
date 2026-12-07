#!/usr/bin/env bash
# One-shot provisioning of the Azure resources + first deployment from your machine.
# Prereqs: Azure CLI (az login), .NET SDK 10.
set -euo pipefail

RG="${RG:-rg-xyzevents}"
LOCATION="${LOCATION:-centralindia}"
BASE="${BASE:-xyzevents}"
: "${SQL_ADMIN_PASSWORD:?Set SQL_ADMIN_PASSWORD (min 12 chars, mixed case + digit + symbol)}"
: "${JWT_KEY:?Set JWT_KEY (random string, >= 32 chars; e.g. openssl rand -base64 48)}"
: "${ADMIN_SEED_PASSWORD:?Set ADMIN_SEED_PASSWORD (initial Admin account password)}"

az group create -n "$RG" -l "$LOCATION" -o none

az deployment group create -g "$RG" -f infra/main.bicep -o none \
  -p baseName="$BASE" sqlAdminPassword="$SQL_ADMIN_PASSWORD" jwtKey="$JWT_KEY" adminSeedPassword="$ADMIN_SEED_PASSWORD"

APP=$(az deployment group show -g "$RG" -n main --query properties.outputs.webAppName.value -o tsv)

dotnet publish src/EventManagement.Api/EventManagement.Api.csproj -c Release -o ./publish
(cd publish && zip -qr ../publish.zip .)

az webapp deploy -g "$RG" -n "$APP" --src-path publish.zip --type zip
echo "Deployed: https://$APP.azurewebsites.net   (health: /health)"
