# DevOpsInsiderTrust — Final Manual Configuration Checklist

**Repository:** `D:\Pawan_kumar\2026\future_project\devopsinsidertrust`
**Status:** Phase 9+ — pending Azure DEV deployment
**Purpose:** Complete table of every manual input required before deploying to Azure. No real secrets — placeholder values only.

---

## Instructions

1. Work through the table top to bottom. Each row is one manual action or value you must supply.
2. "Location" = where the value belongs: Azure, GitHub (repo variables/secrets), local Windows (your dev machine), or application configuration (appsettings / Helm values).
3. "M/O" = Mandatory or Optional. Mandatory items block deployment; Optional items are nice-to-have or feature-gated.
4. Never paste real secrets, API keys, passwords, or JWT signing keys into chat, email, or git. Use Azure Key Vault or GitHub Secrets.
5. Validate each item using the listed command before proceeding to the next phase.

---

## Configuration Checklist Table

| # | What you need to provide or do | Exact file path | Exact variable / setting / field name | Example placeholder value | Where to obtain the value | Location | M/O | Validation command / verification step | Security warning |
|---|-------------------------------|-----------------|--------------------------------------|---------------------------|---------------------------|----------|-----|----------------------------------------|------------------|
| 1 | Azure subscription ID | `infrastructure/terraform/environments/dev/providers.tf` | `subscription_id` | `11111111-1111-1111-1111-111111111111` | `az account show` → `id` | GitHub secret `AZURE_SUBSCRIPTION_ID` + Terraform provider | Mandatory | `az account show` | Never commit subscription ID to code; use GitHub secret |
| 2 | Azure tenant ID | `infrastructure/terraform/environments/dev/providers.tf` | `tenant_id` | `22222222-2222-2222-2222-222222222222` | `az account show` → `tenantId` | GitHub secret `AZURE_TENANT_ID` + Terraform provider | Mandatory | `az account show` | Tenant ID identifies your Entra ID directory |
| 3 | Target Azure region | `infrastructure/terraform/environments/dev/main.tf` | `local.location` | `eastus` | Your preference; near your users | Application configuration (Terraform variables) | Mandatory | `az account list-locations -o table` | Choose region with required SKUs available |
| 4 | Azure resource naming convention | `infrastructure/terraform/environments/dev/main.tf` | Module names: `rg-devopsinsidertrust-dev`, `aks-devopsinsidertrust-dev`, etc. | `rg-devopsinsidertrust-dev` | Your org naming standard | Application configuration (Terraform) | Mandatory | `terraform plan` (inspect resource names) | Avoid embedding project-internal names in public DNS |
| 5 | Monthly Azure budget | Azure Portal → Cost Management → Budgets | Budget amount | `200.00` USD/month (dev) | Your finance / spending limit | Azure | Mandatory | Azure Portal: Cost Management → Budgets | Set alert at 80% and 100% of budget |
| 6 | Azure service quotas | Azure Portal → Subscriptions → Usage + quotas | Compute, ACR, AKS, MySQL, Cosmos DB, Redis quotas | `AKS: 1 cluster`, `MySQL: 2 servers` | `az vm list-usage --location eastus` | Azure | Mandatory | `az vm list-usage -l eastus` | Request quota increase early if deploying prod |
| 7 | Terraform remote state storage account | `infrastructure/terraform/environments/dev/backend.tf` | `storage_account_name`, `container_name`, `key` | `stdevopsinsiderdev001`, `tfstate-dev`, `devopsinsidertrust.tfstate` | Create via `az storage account create` or Azure Portal | Azure (Terraform backend) | Mandatory | `terraform init` then `terraform plan` | Enable blob versioning and soft delete on state container |
| 8 | Terraform state container | `infrastructure/terraform/environments/dev/backend.tf` | `container_name` | `tfstate-dev` | Created with storage account | Azure | Mandatory | `terraform init` succeeds | State file contains secrets — restrict access via RBAC |
| 9 | Azure Key Vault name | `infrastructure/terraform/modules/key_vault/variables.tf` | `key_vault_name` | `kv-dit-dev-dev` | Created by Terraform module | Azure | Mandatory | `az keyvault list --resource-group rg-devopsinsidertrust-dev` | Key Vault access policy controls who can read secrets |
| 10 | Key Vault secrets (all services) | Azure Portal → Key Vault → Secrets | `jwt-signing-key`, `stripe-secret-key`, `stripe-webhook-secret`, `sendgrid-api-key`, `twilio-account-sid`, `twilio-auth-token`, `mysql-admin-password`, `redis-access-key`, `cosmos-connection-string` | `min-32-chars-random-string`, `sk_test_...`, `whsec_...`, `SG.xxxx`, `ACxxxx`, `auth_token`, `ChangeMe123!`, `RedisPrimaryKey==`, `AccountEndpoint=...` | Create manually in Key Vault or via `az keyvault secret set` | Azure | Mandatory | `az keyvault secret list --vault-name <kv-name>` | Never store real secrets in appsettings, Helm values, or git |
| 11 | GitHub: AZURE_CLIENT_ID | GitHub Repo → Settings → Secrets and variables → Actions | Repository secret `AZURE_CLIENT_ID` | `33333333-3333-3333-3333-333333333333` | Azure AD app registration (client ID) | GitHub | Mandatory | Workflow OIDC login succeeds | Treat as secret; do not log it |
| 12 | GitHub: AZURE_TENANT_ID | GitHub Repo → Settings → Secrets and variables → Actions | Repository secret `AZURE_TENANT_ID` | `22222222-2222-2222-2222-222222222222` | Azure AD app registration (tenant ID) | GitHub | Mandatory | Workflow OIDC login succeeds | |
| 13 | GitHub: AZURE_SUBSCRIPTION_ID | GitHub Repo → Settings → Secrets and variables → Actions | Repository secret `AZURE_SUBSCRIPTION_ID` | `11111111-1111-1111-1111-111111111111` | `az account show` → `id` | GitHub | Mandatory | Workflow OIDC login succeeds | |
| 14 | GitHub: ACR_LOGIN_SERVER | GitHub Repo → Settings → Secrets and variables → Actions | Repository variable `ACR_LOGIN_SERVER` | `acrditdev.azurecr.io` | Azure Container Registry overview | GitHub | Mandatory | `docker login <acr-login-server>` | |
| 15 | GitHub: RESOURCE_GROUP | GitHub Repo → Settings → Secrets and variables → Actions | Repository variable `RESOURCE_GROUP` | `rg-devopsinsidertrust-dev` | Terraform output or Azure Portal | GitHub | Mandatory | `az group show -n <rg-name>` | |
| 16 | GitHub OIDC federation | Azure AD → App registrations → `<git-oidc-app>` → Federated credentials | Issuer: `https://token.actions.githubusercontent.com`; Subject: `repo:<org>/<repo>:ref:refs/heads/main` | `repo:myorg/devopsinsidertrust:ref:refs/heads/main` | Azure AD app registration | Azure + GitHub | Mandatory | `az login --federated-client-id ...` in workflow | Subject must exactly match GitHub repo path and branch |
| 17 | GitHub RBAC role assignment | Azure Portal → IAM → Role assignments | `Contributor` on target resource group (or `Owner` for bootstrap) | `Contributor` | Azure AD app registration | Azure | Mandatory | `az role assignment list --assignee <client-id>` | Least privilege: use Contributor, not Owner, where possible |
| 18 | Environment protection rules (QA/PROD) | GitHub Repo → Settings → Environments | `qa`, `prod` environments with required reviewers | `1 reviewer` (qa), `2 reviewers` (prod) | GitHub repo settings | GitHub | Mandatory | Open a PR targeting main; check deployment gate | Do not bypass production approvals |
| 19 | Frontend: API base URL | `frontend/.env.development` or `frontend/.env.production` | `VITE_API_BASE_URL` | `https://api-gateway-dev.eastus.cloudapp.azure.com` | Your gateway endpoint after deploy | Local Windows (dev) / Application config | Mandatory | `npm run dev` then browser loads API | Never hardcode production URL in source; use env var |
| 20 | Backend: JWT signing key | Azure Key Vault secret `jwt-signing-key` | `Jwt:Key` | `min-32-chars-random-string-at-least-32` | Generate: `openssl rand -base64 32` | Azure Key Vault + application config | Mandatory | `dotnet build` (startup enforces >= 32 chars) | Rotate if ever exposed; never commit |
| 21 | Backend: MySQL connection string | Azure Key Vault secret `mysql-admin-password` + appsettings | `ConnectionStrings:MySql` / `Database:ConnectionString` | `Server=mysql-dev.mysql.database.azure.com;Database=ditdb;Uid=admin;Pwd=...` | Azure Database for MySQL Flexible Server | Azure + application config | Mandatory | `dotnet ef database update` or service `/health` | Password stored in Key Vault, not in connection string committed to git |
| 22 | Backend: Redis connection string | Azure Key Vault secret `redis-access-key` | `Cache:Redis:ConnectionString` | `redis-dev.redis.cache.windows.net:6380,password=...,ssl=True` | Azure Cache for Redis | Azure + application config | Optional (dev can use local Docker Redis) | Service `/health` shows cache healthy | Access key grants full cache access |
| 23 | Stripe secret key | Azure Key Vault secret `stripe-secret-key` | `Stripe:SecretKey` | `sk_test_51...` | Stripe Dashboard → Developers → API keys | Azure Key Vault + fundraising-service config | Mandatory (for payments) | `POST /api/v1/donations` returns 201 | Use test keys in dev/QA; live keys only in prod |
| 24 | Stripe webhook secret | Azure Key Vault secret `stripe-webhook-secret` | `Stripe:WebhookSecret` | `whsec_...` | Stripe Dashboard → Developers → Webhooks → Signing secret | Azure Key Vault + fundraising-service config | Mandatory (for payments) | Stripe sends test event; endpoint returns 200 | Webhook secret validates Stripe signature — never expose |
| 25 | Stripe webhook endpoint URL | Stripe Dashboard → Developers → Webhooks → Add endpoint | Endpoint URL | `https://api-gateway-dev/.../api/v1/donations/webhook` | Your deployed gateway URL | Stripe Dashboard | Mandatory (for payments) | Stripe test webhook delivers 200 | Must be publicly reachable by Stripe |
| 26 | SendGrid API key | Azure Key Vault secret `sendgrid-api-key` | `Email:SendGrid:ApiKey` | `SG.xxxx...` | SendGrid Dashboard → Settings → API Keys | Azure Key Vault + notification-service config | Optional (email disabled until supplied) | `POST /api/v1/notifications/test-email` returns 200 | API key can send email on your behalf |
| 27 | SMTP host/port/credentials | Application config (notification-service) | `Email:Smtp:Host`, `Port`, `User`, `Pass` | `smtp.sendgrid.net`, `587`, `apikey`, `SG.xxxx` | Your SMTP provider | Application config | Optional | Test email delivers to inbox | SMTP credentials in appsettings must be from Key Vault in prod |
| 28 | Twilio Account SID | Azure Key Vault secret `twilio-account-sid` | `Sms:Twilio:AccountSid` | `ACxxxx...` | Twilio Console → Account info | Azure Key Vault + notification-service config | Optional (SMS disabled until supplied) | SMS endpoint no longer returns "disabled" | |
| 29 | Twilio Auth Token | Azure Key Vault secret `twilio-auth-token` | `Sms:Twilio:AuthToken` | `your_auth_token` | Twilio Console → Account info | Azure Key Vault + notification-service config | Optional | SMS endpoint no longer returns "disabled" | |
| 30 | Domain name | Your DNS provider (registrar) | Custom domain | `devopsinsidertrust.example.com` | Purchase from registrar | Azure / DNS provider | Optional (prod only) | `nslookup <domain>` resolves to ingress IP | |
| 31 | DNS A record / CNAME | Your DNS provider | A record or CNAME pointing to AKS ingress IP or Front Door | `api.devopsinsidertrust.example.com` → `203.0.113.10` | Azure Portal → AKS ingress external IP | DNS provider | Optional (prod only) | `curl https://<domain>/health` returns 200 | |
| 32 | HTTPS certificate | cert-manager + Let's Encrypt, or Azure Front Door managed cert | TLS certificate for domain | `*.devopsinsidertrust.example.com` | Let's Encrypt or Azure Front Door | Azure | Optional (prod only) | `curl -I https://<domain>/` returns HTTP 200 with TLS | Never self-signed in production |
| 33 | Database migrations applied | `services/*/Data/*DbContext.cs` migrations | EF Core migrations | `20261217000000_InitialCreate` | `dotnet ef migrations add` then `dotnet ef database update` | Application configuration | Mandatory | `curl /health` returns 200; tables exist in MySQL | Do not run destructive migrations in production |
| 34 | Voting approval threshold | `appsettings.*.json` or environment variable | `Voting:ApprovalThresholdPercent` | `80` | Product decision (80% of cast votes) | Application config | Mandatory | `POST /api/v1/votes` — proposal passes at >= 80% | Document whether threshold is cast votes or eligible members (ADR-004: cast votes) |
| 35 | Production deployment approval | GitHub Repo → Settings → Environments → `prod` | Required reviewers | `2 reviewers` | GitHub repo settings | GitHub | Mandatory (prod) | `prod` deployment requires approval before running | Never deploy to prod without approval (rule #9) |
| 36 | .gitignore excludes secrets/build outputs | `.gitignore` | Patterns for `.env`, `bin/`, `obj/`, `.terraform/`, `*.tfstate*`, `*.pem`, `*.key` | (see `.gitignore` file) | Repository root | Local Windows + Git | Mandatory | `git status` — no secrets or build artifacts shown | Committing secrets is a critical security incident |

---

## Pre-Deployment Validation Checklist

Run these in order before `terraform apply` in DEV:

```bash
# 1. Azure login and subscription
az login
az account set --subscription "<SUBSCRIPTION_ID>"
az account show

# 2. Terraform init and validate
cd infrastructure/terraform/environments/dev
terraform init
terraform fmt -check
terraform validate

# 3. Terraform plan (review — do not apply yet)
terraform plan -out=tfplan.dev

# 4. Confirm all GitHub secrets are set (via GitHub UI or gh CLI)
gh secret list

# 5. Confirm Helm charts lint
cd deployment/helm
helm lint ./api-gateway
helm lint ./user-service
helm lint ./fundraising-service

# 6. Confirm solution builds
dotnet build DevOpsInsiderTrust.sln

# 7. Only after all above pass, and with user approval:
terraform apply tfplan.dev
```

---

## Security Warnings (Read Before Proceeding)

1. **Never commit secrets.** `Jwt:Key`, `Stripe:SecretKey`, `sendgrid-api-key`, `twilio-auth-token`, database passwords, and Redis keys must live in Azure Key Vault or GitHub Secrets — never in `appsettings.json`, Helm values, or git.
2. **Never paste credentials into chat.** All secret entry happens via Azure Portal, Key Vault, `az keyvault secret set`, or GitHub repo settings.
3. **Rotate anything ever exposed.** If a secret accidentally reaches git or chat, treat it as compromised and rotate immediately.
4. **Least privilege.** GitHub OIDC app registration should have `Contributor` on the target resource group only, not `Owner` at subscription scope.
5. **State file sensitivity.** Terraform state can contain secret values. Enable Azure Blob Storage soft delete and versioning; restrict container access via RBAC.
6. **Production approval.** Do not run `terraform apply` or deploy to production without explicit user approval (non-negotiable rule #9).

---

## Next Step

After completing items 1–36 (and receiving user approval for Phase 9), run `terraform apply` in the DEV environment to provision Azure infrastructure, then proceed to application deployment (Phase 9) per `docs/DEPLOYMENT_GUIDE.md`.