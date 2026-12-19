# DevOpsInsiderTrust — Deployment Guide

**Repository:** `D:\Pawan_kumar\2026\future_project\devopsinsidertrust`
**Status:** Phase 9+ — Azure DEV deployment pending user approval
**Audience:** Platform engineers, DevOps engineers, cluster administrators

---

## 1. Prerequisites

Before deploying, you must have:

| Prerequisite | Details |
|-------------|---------|
| Azure CLI (`az`) | Installed and logged in (`az login`) |
| Terraform | `>= 1.5.0` (see `.terraform-version`) |
| Helm | Installed (for K8s deployments) |
| kubectl | Installed and configured for target AKS cluster |
| .NET 8 SDK | For local builds and tests |
| Node.js 20+ | For frontend builds |
| Docker | For container image builds |
| GitHub repository | With OIDC federation configured (see Section 7) |

---

## 2. Azure Authentication

Do **not** paste credentials into chat. Perform these steps locally:

```bash
# Login to Azure (interactive)
az login

# List available subscriptions
az account list --output table

# Select the subscription to use
az account set --subscription "<SUBSCRIPTION_ID>"

# Verify
az account show
```

---

## 3. Terraform Remote State Bootstrap

Terraform state is stored in Azure Blob Storage. The storage account must exist before any environment can use remote state.

### 3.1 Bootstrap the state storage account (one-time)

```bash
cd infrastructure/terraform/environments/dev

# Initialize with local backend first (or use a manually created storage account)
terraform init

# Apply just the storage module to create the state container
# (This requires Azure login and subscription selection)
```

### 3.2 Switch to remote state

After the storage account exists, update `backend.tf` with:

```hcl
backend "azurerm" {
  resource_group_name  = "rg-devopsinsidertrust-dev"
  storage_account_name = "stdevopsinsiderdev001"   # replace with your storage account
  container_name       = "tfstate-dev"
  key                  = "devopsinsidertrust.tfstate"
}
```

Then run:

```bash
terraform init -reconfigure
```

**State locking:** Azure Blob Storage backend provides native locking — do not run concurrent applies.

---

## 4. Infrastructure Deployment (Dev)

```bash
cd infrastructure/terraform/environments/dev

# Initialize with remote backend
terraform init

# Format check
terraform fmt -check

# Validate
terraform validate

# Plan (review before apply)
terraform plan -out=tfplan

# Apply — REQUIRES USER APPROVAL
terraform apply tfplan
```

### Deployment order (handled by Terraform dependency graph):

1. `resource-group` → `storage-account` (holds remote state)
2. `key-vault`, `managed-identities`, `virtual-network`
3. `private-endpoints` (depends on VNet + target services)
4. `mysql-flexible-server`, `cosmos-db`, `cache-for-redis`, `log-analytics`
5. `container-registry`, `kubernetes-service`

**Do not** run `terraform apply` in production without explicit approval.

---

## 5. Application Deployment to AKS

### 5.1 Get AKS credentials

```bash
az aks get-credentials --resource-group rg-devopsinsidertrust-dev --name aks-dit-dev-eastus
```

### 5.2 Build and push Docker images to ACR

```bash
# Login to ACR via Azure OIDC (CI/CD) or az acr login (local)
az acr login --name acrditdev

# Build and push each service
docker build -t acrditdev.azurecr.io/user-service:dev -f services/user-service/Dockerfile services/user-service/
docker push acrditdev.azurecr.io/user-service:dev

# Repeat for fundraising-service, voting-service, blood-donation-service, notification-service, api-gateway, frontend
```

### 5.3 Deploy with Helm

```bash
cd deployment/helm

# Deploy each service chart
helm upgrade --install user-service ./user-service \
  --namespace dev --create-namespace \
  -f values-dev.yaml

helm upgrade --install fundraising-service ./fundraising-service \
  --namespace dev \
  -f values-dev.yaml

# Repeat for voting-service, blood-donation-service, notification-service, api-gateway, frontend
```

### 5.4 Verify deployments

```bash
kubectl get pods -n dev
kubectl get services -n dev
kubectl get ingress -n dev
```

Health check endpoint per service: `GET /health`

---

## 6. Secrets Injection

Production secrets are stored in Azure Key Vault and injected into Kubernetes as secrets.

### 6.1 Key Vault secrets to configure

| Secret Name | Service | Example Placeholder |
|-------------|---------|---------------------|
| `mysql-admin-password` | All MySQL services | `ChangeMe123!` |
| `redis-access-key` | All services | `RedisPrimaryKey==` |
| `stripe-secret-key` | fundraising-service | `sk_test_...` |
| `stripe-webhook-secret` | fundraising-service | `whsec_...` |
| `jwt-signing-key` | user-service, api-gateway | `min-32-chars-random-string` |
| `sendgrid-api-key` | notification-service | `SG.xxxx` |
| `twilio-account-sid` | notification-service | `ACxxxx` |
| `twilio-auth-token` | notification-service | `auth_token` |
| `cosmos-connection-string` | blood-donation-service | `AccountEndpoint=...` |

### 6.2 Create Kubernetes secrets (from Key Vault values)

```bash
kubectl create secret generic app-secrets \
  --namespace dev \
  --from-literal=jwt-signing-key="<from-key-vault>" \
  --from-literal=stripe-secret-key="<from-key-vault>" \
  --from-literal=mysql-password="<from-key-vault>"
```

**Never** store production secrets in plain-text Helm values or Kubernetes manifests.

---

## 7. GitHub Actions OIDC Federation Setup

CI/CD uses OIDC federation (no long-lived client secrets). One-time setup:

1. Create an Azure AD app registration for GitHub Actions.
2. Add federated identity credentials:
   - Issuer: `https://token.actions.githubusercontent.com`
   - Subject: `repo:<org>/<repo>:ref:refs/heads/main` (per environment)
3. Assign RBAC roles: Contributor on the target resource group.
4. Add GitHub repository variables/secrets:
   - `AZURE_CLIENT_ID` — app registration client ID
   - `AZURE_TENANT_ID` — Azure AD tenant ID
   - `AZURE_SUBSCRIPTION_ID` — target subscription ID
   - `ACR_LOGIN_SERVER` — e.g., `acrditdev.azurecr.io`
   - `RESOURCE_GROUP` — e.g., `rg-devopsinsidertrust-dev`

Environment protection rules:
- `dev`: no required reviewers
- `qa`: 1 required reviewer
- `prod`: 2 required reviewers

---

## 8. Ingress, HTTPS, and DNS

Configure **after** infrastructure and applications are deployed:

1. **Domain:** Provide your custom domain name.
2. **DNS:** Create A record or CNAME pointing to AKS ingress IP / Front Door frontend.
3. **HTTPS:** Use cert-manager + Let's Encrypt, or Azure Front Door managed certificates.
4. **Ingress:** Update `deployment/helm/*/values-prod.yaml` with your hostnames.

Do not configure production DNS/HTTPS until you have supplied domain and certificate information.

---

## 9. Verification Checklist

| Step | Command | Expected |
|------|---------|----------|
| Build all services | `dotnet build DevOpsInsiderTrust.sln` | 0 errors, 0 warnings |
| Health check | `kubectl get pods -n dev` | All pods Running |
| Service endpoint | `curl https://<gateway>/health` | HTTP 200 |
| User register | `POST /api/v1/users/register` | 201 Created |
| User login | `POST /api/v1/users/login` | 200 + JWT |
| Donation | `POST /api/v1/donations` | 201 Created (auth required) |
| Blood donor | `POST /api/v1/blood/donors/profile` | 201 Created |
| Help request | `POST /api/v1/help/requests` | 201 Created |
| Voting | `POST /api/v1/votes` | 201 Created |
| Notification | `POST /api/v1/notifications/test-email` | 200 (stub) |

---

## 10. Rollback

### Application rollback

```bash
helm rollback <release-name> <revision> --namespace dev
# or
kubectl rollout undo deployment/<service> -n dev
```

### Infrastructure rollback

```bash
terraform apply <previous-tfplan>
```
Or restore state from Azure Blob Storage versioning.

### Database rollback

Not automated. Use Azure MySQL point-in-time restore (RPO < 1 hr).

---

## 11. Items Requiring User Action

| # | Item | Where to configure |
|---|------|-------------------|
| 1 | Azure subscription selection | `az account set` |
| 2 | Region and naming convention | `terraform.tfvars` per environment |
| 3 | Terraform state storage account | Azure Portal or `az storage account create` |
| 4 | Key Vault name and secrets | Azure Portal / Key Vault |
| 5 | GitHub OIDC federation | Azure AD + GitHub repo settings |
| 6 | Stripe API keys + webhook secret | Stripe Dashboard → Key Vault |
| 7 | Email/SMS credentials | SendGrid/Twilio → Key Vault |
| 8 | Domain name + DNS | Your DNS provider |
| 9 | HTTPS certificate | cert-manager / Front Door |
| 10 | Voting threshold approval | `Voting:ApprovalThresholdPercent` (default 80%) |

---

**Security warning:** Never commit real secrets, passwords, API keys, JWT signing keys, or Terraform state files to version control. All production secrets must be in Azure Key Vault.