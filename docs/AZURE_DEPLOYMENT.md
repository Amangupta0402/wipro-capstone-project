# Deploying to Azure

## 1. Provision (once)
```bash
az login
export SQL_ADMIN_PASSWORD='<strong password>' JWT_KEY="$(openssl rand -base64 48)" ADMIN_SEED_PASSWORD='<initial admin password>'
./scripts/deploy-azure.sh        # creates RG, App Service + staging slot, Azure SQL, Key Vault, App Insights and deploys
```
Resources come from `infra/main.bicep`. Secrets are stored in Key Vault and read by the app's Managed Identity - nothing sensitive is in app settings or Git.

Before deploying, generate and commit the EF migration (`./scripts/add-migration.sh InitialCreate`), otherwise the app uses `EnsureCreated`.

## 2. CI/CD with GitHub Actions (OIDC, no stored passwords)
1. Create an Entra app registration and add a **federated credential** for your repo (`repo:<org>/<repo>:environment:staging` and `...:environment:production`).
2. Grant it **Contributor** on the resource group.
3. In GitHub: secrets `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`; variables `AZURE_WEBAPP_NAME`, `AZURE_RESOURCE_GROUP` (names are in the Bicep outputs).
4. Create environments `staging` and `production`; add required reviewers to `production`.
5. Push to `main`: build + test -> deploy to **staging** -> health check -> approval -> **swap** to production.

## 3. Notes
- Staging and production share one database in this template. Use a separate DB/connection secret per slot for isolation.
- Azure SQL firewall allows Azure services; use Private Endpoint for stricter production networking.
- Replace `LoggingEmailService` with Azure Communication Services Email/SendGrid to send real e-mail.
- Multiple instances run migrations at startup; for scale-out run migrations as a pipeline step instead.
