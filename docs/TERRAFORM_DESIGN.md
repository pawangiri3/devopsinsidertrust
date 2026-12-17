# DevOpsInsiderTrust — Terraform Infrastructure Design (Phase 4)

**Status:** Proposed (Phase 4 — pending implementation)  
**Layout:** `infrastructure/terraform/modules/` + `infrastructure/terraform/environments/{dev,qa,prod}/`

---

## 1. Proposed Folder Structure

```
infrastructure/terraform/
├── modules/
│   ├── resource-group/
│   │   ├── main.tf
│   │   ├── variables.tf
│   │   ├── outputs.tf
│   │   └── versions.tf
│   ├── virtual-network/
│   │   ├── main.tf            # VNet, subnets, NSGs, private endpoints
│   │   ├── variables.tf
│   │   ├── outputs.tf
│   │   └── versions.tf
│   ├── container-registry/
│   │   ├── main.tf            # ACR (SKU, admin enabled, webhooks)
│   │   ├── variables.tf
│   │   ├── outputs.tf
│   │   └── versions.tf
│   ├── kubernetes-service/
│   │   ├── main.tf            # AKS (node pools, CNI, addons, MSI)
│   │   ├── variables.tf
│   │   ├── outputs.tf
│   │   └── versions.tf
│   ├── key-vault/
│   │   ├── main.tf            # Key Vault, access policies (RBAC model), secrets
│   │   ├── variables.tf
│   │   ├── outputs.tf
│   │   └── versions.tf
│   ├── managed-identities/
│   │   ├── main.tf            # User-assigned MI per service
│   │   ├── variables.tf
│   │   ├── outputs.tf
│   │   └── versions.tf
│   ├── storage-account/
│   │   ├── main.tf            # Storage for Terraform remote state + backups
│   │   ├── variables.tf
│   │   ├── outputs.tf
│   │   └── versions.tf
│   ├── mysql-flexible-server/
│   │   ├── main.tf            # Azure Database for MySQL Flexible Server
│   │   ├── variables.tf
│   │   ├── outputs.tf
│   │   └── versions.tf
│   ├── cosmos-db/
│   │   ├── main.tf            # Cosmos DB (MongoDB API)
│   │   ├── variables.tf
│   │   ├── outputs.tf
│   │   └── versions.tf
│   ├── cache-for-redis/
│   │   ├── main.tf            # Azure Cache for Redis
│   │   ├── variables.tf
│   │   ├── outputs.tf
│   │   └── versions.tf
│   ├── log-analytics/
│   │   ├── main.tf            # Log Analytics Workspace + Azure Monitor
│   │   ├── variables.tf
│   │   ├── outputs.tf
│   │   └── versions.tf
│   └── private-endpoints/
│       ├── main.tf            # Private Endpoints + Private DNS zones
│       ├── variables.tf
│       ├── outputs.tf
│       └── versions.tf
├── environments/
│   ├── dev/
│   │   ├── main.tf            # Module calls, provider, backend
│   │   ├── variables.tf
│   │   ├── terraform.tfvars   # dev values (non-secret)
│   │   └── backend.tfvars     # remote state config
│   ├── qa/
│   │   ├── main.tf
│   │   ├── variables.tf
│   │   ├── terraform.tfvars
│   │   └── backend.tfvars
│   └── prod/
│       ├── main.tf
│       ├── variables.tf
│       ├── terraform.tfvars
│       └── backend.tfvars
├── .terraform-version
└── .gitignore                 # .terraform/, *.tfstate*, *.tfvars.*
```

**Rules applied:**
- Every module: `main.tf`, `variables.tf`, `outputs.tf`, `versions.tf` — parameterized, environment-independent, no hardcoded subscription/tenant/credential values.
- Environments call modules with their own `terraform.tfvars`; secrets never in `.tfvars` files (they go into Key Vault via pipeline or `azurerm_key_vault_secret` data sources).
- Remote state: Azure Blob Storage (one storage account, one container per environment).

---

## 2. Module Dependency Diagram (Mermaid)

```mermaid
graph TD
    subgraph RG["Resource Group"]
    RG[resource-group]
    end

    subgraph ST["State Storage"]
    SA[storage-account]
    end

    subgraph NET["Networking"]
    VNET[virtual-network]
    PE[private-endpoints]
    end

    subgraph SEC["Security"]
    KV[key-vault]
    MI[managed-identities]
    end

    subgraph DATA["Data Services"]
    MYSQL[mysql-flexible-server]
    COSMOS[cosmos-db]
    REDIS[cache-for-redis]
    end

    subgraph OBS["Observability"]
    LA[log-analytics]
    end

    subgraph K8S["Compute / Registry"]
    ACR[container-registry]
    AKS[kubernetes-service]
    end

    RG --> VNET
    RG --> SA
    RG --> KV
    RG --> MI
    RG --> ACR
    RG --> AKS
    RG --> MYSQL
    RG --> COSMOS
    RG --> REDIS
    RG --> LA

    VNET --> PE
    PE --> MYSQL
    PE --> COSMOS
    PE --> REDIS
    PE --> KV

    KV --> MI
    MI --> AKS
    ACR --> AKS
    LA --> AKS

    style RG fill:#e1f5fe
    style KV fill:#fff3e0
    style AKS fill:#e8f5e9
```

**Dependency order (apply sequence):**
1. `resource-group` → `storage-account` (holds remote state for everything after)
2. `key-vault`, `managed-identities`, `virtual-network`
3. `private-endpoints` (depends on VNet + target services)
4. `mysql-flexible-server`, `cosmos-db`, `cache-for-redis`, `log-analytics`
5. `container-registry`, `kubernetes-service` (depends on VNet, MI, ACR)

Within an environment, `terraform apply` with dependency-aware module ordering handles this automatically via `depends_on` and output references.

---

## 3. Module Specifications (Parameterized Templates)

### 3.1 resource-group
**Inputs:** `name`, `location`, `tags`, `environment`
**Outputs:** `resource_group_id`, `resource_group_name`, `location`
**Notes:** Single module reused across dev/qa/prod via different `name`/`location`/`tags`.

### 3.2 virtual-network
**Inputs:** `name`, `address_space`, `subnets` (list of `{name, prefix, service_endpoints}`), `nsgs` (list of rules), `resource_group_id`, `tags`
**Outputs:** `vnet_id`, `subnet_ids` (map), `nsg_ids` (map)
**Subnets:** `aks-subnet`, `gateway-subnet`, `private-endpoint-subnet` (delegated)

### 3.3 container-registry
**Inputs:** `name`, `sku` (Basic/Standard/Premium), `admin_enabled`, `resource_group_id`, `tags`, `retention_days`
**Outputs:** `acr_id`, `acr_name`, `acr_login_server`

### 3.4 key-vault
**Inputs:** `name`, `resource_group_id`, `sku` (standard/premium), `tenant_id`, `tags`, `purge_protection`, `soft_delete_retention_days`
**Outputs:** `key_vault_id`, `key_vault_name`, `key_vault_uri`
**Secrets:** Managed via `azurerm_key_vault_secret` resources referenced by environment (secret values injected by CI, never in .tf).

### 3.5 managed-identities
**Inputs:** `identity_names` (list), `resource_group_id`, `tags`
**Outputs:** `identities` (map of name → principal_id, client_id, id)
**Roles:** Assigned RBAC on Key Vault (Get/List secrets), Storage (reader), etc.

### 3.6 storage-account
**Inputs:** `name`, `resource_group_id`, `sku` (Standard_LRS), `kind` (StorageV2), `tags`
**Outputs:** `storage_account_id`, `primary_blob_endpoint`, `primary_access_key` (sensitive)
**Use:** Terraform remote state container + backup storage.

### 3.7 mysql-flexible-server
**Inputs:** `server_name`, `administrator_login`, `resource_group_id`, `location`, `sku_name`, `storage_gb`, `version`, `backup_retention_days`, `subnet_id`, `tags`
**Outputs:** `mysql_server_id`, `mysql_fqdn`, `mysql_port`, `private_dns_zone_id`
**Security:** SSL enforcement on, public access disabled (private endpoint only).

### 3.8 cosmos-db (MongoDB API)
**Inputs:** `account_name`, `resource_group_id`, `location`, `locations` (list for geo-redundancy), `consistency_level`, `subnet_id`, `tags`
**Outputs:** `cosmos_account_id`, `cosmos_endpoint`, `database_name`
**API:** MongoDB API (for blood donation / help requests flexible schema).

### 3.9 cache-for-redis
**Inputs:** `name`, `resource_group_id`, `location`, `sku_name`, `sku_family`, `sku_capacity`, `subnet_id`, `shard_count`, `tags`
**Outputs:** `redis_cache_name`, `redis_hostname`, `redis_port`, `redis_ssl_port`
**Access:** Private endpoint only; Redis Enterprise or Standard SKU.

### 3.10 private-endpoints
**Inputs:** `endpoint_configs` (list: `{name, subnet_id, target_resource_id, subresource_names, private_dns_zone_group_ids}`), `resource_group_id`, `tags`
**Outputs:** `private_endpoint_ids` (map)
**Targets:** MySQL, Cosmos DB, Redis, Key Vault, Storage.

### 3.11 log-analytics
**Inputs:** `workspace_name`, `resource_group_id`, `location`, `retention_days`, `tags`
**Outputs:** `workspace_id`, `workspace_customer_id`
**Sinks:** Container Insights, AKS control-plane logs, service stdout/stderr.

### 3.12 kubernetes-service
**Inputs:** `cluster_name`, `resource_group_id`, `location`, `dns_prefix`, `node_pools` (list), `network_profile`, `addons` (list), `identity` (managed), `acr_id`, `tags`
**Outputs:** `kubernetes_cluster_id`, `kube_config` (sensitive), `aks_fqdn`
**Addons:** `ingress-appgw` or `nginx-ingress`, `monitoring` (Log Analytics), `azure-policy`.

---

## 4. Remote State Configuration

**Backend:** Azure Blob Storage (`azurerm` backend)
- Storage account: created by `modules/storage-account` (bootstrap once, then referenced)
- Container: `tfstate-dev`, `tfstate-qa`, `tfstate-prod`
- Key: `devopsinsidertrust.tfstate`
- Encryption: SSE + customer-managed key in Key Vault (optional)

Each environment's `backend.tfvars`:
```hcl
resource_group_name  = "rg-devopsinsidertrust-dev"
storage_account_name = "stdevopsinsiderdev001"
container_name       = "tfstate-dev"
key                  = "devopsinsidertrust.tfstate"
```

**Bootstrap order:** storage-account module first (local state or manually created storage account), then switch to remote state.

---

## 5. Naming Convention

```
<abbrev>-<project>-<component>-<env>-<region>
```

| Component | Abbreviation | Example |
|-----------|--------------|---------|
| Resource Group | rg | rg-dit-dev-eastus |
| VNet | vnet | vnet-dit-dev-eastus |
| Subnet | snet | snet-aks-dev-eastus |
| NSG | nsg | nsg-aks-dev-eastus |
| ACR | acr | acrditdev.azurecr.io |
| AKS | aks | aks-dit-dev-eastus |
| Key Vault | kv | kv-dit-dev-eastus |
| Managed Identity | mi | mi-dit-users-dev-eastus |
| Storage | st | stdevopsinsiderdev001 |
| MySQL | mysql | mysql-dit-dev-eastus.mysql.database.azure.com |
| Cosmos | cosmos | cosmos-dit-dev-eastus.documents.azure.com |
| Redis | redis | redis-dit-dev-eastus.redis.cache.windows.net |
| Log Analytics | law | law-dit-dev-eastus |
| Private Endpoint | pe | pe-mysql-dit-dev-eastus |
| Private DNS Zone | pdnz | privatelink.mysql.database.azure.com |

---

## 6. Tagging Standard

All resources tagged:
- `environment` = dev | qa | prod
- `project` = devopsinsidertrust
- `managed_by` = terraform
- `owner` = platform-team
- `cost_center` = eng
- `created_date` = <timestamp>

---

## 7. Security & Compliance Controls

- No credentials/passwords in `.tf` or `.tfvars` files. MySQL admin password, Redis access keys, Stripe keys, JWT signing keys stored in Azure Key Vault only.
- Key Vault uses RBAC model; access granted via Managed Identity principal IDs.
- Private Endpoints for all PaaS data services (MySQL, Cosmos DB, Redis, Key Vault, Storage) — no public exposure.
- NSGs restrict ingress to required ports (443, 10250, 8080) and egress as needed.
- AKS node pools: private cluster (no public API server endpoint), Azure CNI, zone redundancy.
- ACR: Premium SKU for geo-replication (prod), content trust, vulnerability scanning via Microsoft Defender for Containers.

---

## 8. Environment Differences

| Setting | dev | qa | prod |
|---------|-----|-----|------|
| MySQL SKU | Burstable (B1s) | General Purpose (D2s) | Memory Optimized (D4s, zone redundant) |
| Cosmos RU/s | 400 (autoscale off) | 1000 (autoscale) | 4000+ (autoscale) |
| Redis SKU | Basic C0 | Standard C1 | Premium P1 (clustered) |
| AKS nodes | 1 (Standard_B2s) | 2 (Standard_D2s_v3) | 3+ (Standard_D4s_v3, zones) |
| Backup retention | 7 days | 14 days | 35 days |
| Log retention | 30 days | 90 days | 365 days |
| Private endpoints | Yes | Yes | Yes |

---

## 9. CI/CD Integration Points (Phase 5 reference)

- `terraform fmt -check` and `terraform validate` on PR
- `terraform plan` on PR (saved as artifact)
- `terraform apply` on merge to `main`/`develop` with environment approval gate
- Backend credentials via Azure OIDC (Service Principal with federated identity — no long-lived secrets)

---

## 10. Risks & Open Questions

- **State locking:** Azure Blob Storage backend provides native locking — confirm no concurrent applies.
- **Private DNS zones:** need `privatelink.*` zones associated with VNet; confirm DNS resolution from AKS pods.
- **Cosmos DB multi-region:** prod may need read regions; dev/qa single region acceptable.
- **AKS public endpoint:** disable entirely in prod; use private cluster + private ingress.
- **Migration from local dev:** current docker-compose hardcoded creds must be replaced by env vars pointing to Key Vault-injected values.
