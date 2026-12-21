# Deploying OutletIQ to Azure (prepared, not active)

Nothing in this repository creates Azure resources or deploys automatically. This document and
`.github/workflows/deploy-azure.yml` describe how the project *would* run on Azure, so the setup is ready
when you want it. The workflow only runs when started by hand from the Actions tab.

## Target architecture

```
GitHub Actions ──(OIDC)──► Azure Container Registry (outletiq-api, outletiq-web images)
                                   │
                 Azure Container Apps environment
                 ├── web  (nginx + Angular, external ingress, port 80, API_URL=http://api)
                 └── api  (ASP.NET Core, internal ingress, target port 8080)
                          │                       │
     Azure Database for PostgreSQL          Azure Cache for Redis
       (Flexible Server, v17)
                          │
                   Azure Key Vault (Jwt--Key, connection strings, AI key)
```

## One-time setup (Azure CLI)

```bash
RG=rg-outletiq; LOC=centralindia; ACR=outletiqacr$RANDOM; ENV=cae-outletiq
az group create -n $RG -l $LOC
az acr create -g $RG -n $ACR --sku Basic
az containerapp env create -g $RG -n $ENV -l $LOC

# PostgreSQL Flexible Server and Redis (choose sizes for your budget)
az postgres flexible-server create -g $RG -n pg-outletiq --version 17 --tier Burstable --sku-name Standard_B1ms \
  --admin-user outletiq_admin --admin-password '<strong password>' --database-name outletiq
az redis create -g $RG -n redis-outletiq -l $LOC --sku Basic --vm-size c0

# Container apps (first deploy with a public placeholder image; the workflow replaces it)
az containerapp create -g $RG -n api --environment $ENV --image mcr.microsoft.com/dotnet/samples:aspnetapp \
  --ingress internal --target-port 8080 --registry-server $ACR.azurecr.io
az containerapp create -g $RG -n web --environment $ENV --image nginx:alpine \
  --ingress external --target-port 80 --env-vars API_URL=http://api --registry-server $ACR.azurecr.io
```

Inside a Container Apps environment, other apps are reachable by name (`http://api`) through the internal
ingress on port 80, which is why the web app sets `API_URL=http://api` instead of the docker-compose
default `http://api:8080`.

## API settings (store secrets in Key Vault or as Container Apps secrets)

| Setting | Value |
|---------|-------|
| `ConnectionStrings__Postgres` | `Host=pg-outletiq.postgres.database.azure.com;Database=outletiq;Username=outletiq_admin;Password=...;SSL Mode=Require` |
| `ConnectionStrings__Redis` | `redis-outletiq.redis.cache.windows.net:6380,password=...,ssl=True,abortConnect=False` |
| `Jwt__Key` | 48+ random characters |
| `Database__MigrateOnStartup` | `true` for a single replica; with several replicas run migrations as a pipeline step instead |
| `Database__SeedDemoData` | `false` in production |
| `Ai__Provider` / `Ai__ApiKey` | `Fake`, or `Anthropic` with the key from Key Vault |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` |

The admin user created with the Flexible Server needs the `CREATEROLE` right for the
`AddAiReadOnlyViews` migration (it creates the `outletiq_ai_reader` role). The server admin has it by default.

## GitHub configuration for the workflow

1. Create an Entra ID app registration with a **federated credential** for this repository (environment
   `staging` / `production`). This is the OIDC trust: no client secret is stored in GitHub.
2. Give it `AcrPush` on the registry and `Contributor` on the resource group.
3. In the repository settings add:
   - Secrets: `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`
   - Variables: `ACR_LOGIN_SERVER`, `AZURE_RESOURCE_GROUP`, `API_CONTAINER_APP` (`api`), `WEB_CONTAINER_APP` (`web`)
4. Run **Actions → Deploy to Azure → Run workflow**.

## Production checklist

- [ ] Migrations as a separate step (`dotnet ef migrations bundle`) before rolling out new revisions
- [ ] Health probes on `/health` for the API container app
- [ ] Application Insights / OpenTelemetry for logs and traces
- [ ] Automated PostgreSQL backups and a tested restore
- [ ] Rotate `Jwt__Key` and database passwords through Key Vault
