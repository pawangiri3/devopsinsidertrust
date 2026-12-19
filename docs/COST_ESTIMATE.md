# DevOpsInsiderTrust — Azure Cost Estimate

**Repository:** `D:\Pawan_kumar\2026\future_project\devopsinsidertrust`
**Status:** Phase 9+ — estimates for DEV environment; production requires user-approved sizing
**Date:** 2026-12-17
**Currency:** USD (estimated, pay-as-you-go, East US region)

---

## 1. Pricing Basis

- Region: East US (can be changed per environment)
- Pricing: Azure pay-as-you-go list prices (2026 estimates)
- All figures are **monthly estimates** unless noted
- Actual costs will vary with usage, region, reserved instances, and Azure discounts
- **Do not** create any Azure resources without explicit user approval (rule #8)

---

## 2. DEV Environment — Estimated Monthly Cost

| Component | SKU / Tier | Qty | Est. Monthly Cost | Notes |
|-----------|-----------|-----|-------------------|-------|
| Resource Group | — | 1 | $0.00 | Free |
| Virtual Network | Default | 1 | ~$0.00 | VNet itself is free; NAT gateway / outbound data transfer charged separately |
| Subnets + NSGs | — | 4 | $0.00 | Free |
| Azure Container Registry | Basic | 1 | ~$5.00 | 10 GB storage included; ~$0.10/GB beyond |
| AKS (cluster control plane) | Free tier | 1 | $0.00 | AKS control plane is free; pay only for worker nodes |
| AKS worker node | Standard_B2s | 1 | ~$45.00 | 2 vCPU, 4 GiB; dev-sized |
| Azure Managed Disk (node) | Premium SSD, 64 GiB | 1 | ~$8.00 | Managed disk for worker node |
| Azure Key Vault | Standard | 1 | ~$3.00 | ~$0.03 per 10,000 operations; dev usage minimal |
| MySQL Flexible Server | Burstable, B1ms | 1 | ~$15.00 | 2 vCores, 4 GiB RAM; dev tier |
| MySQL storage | Premium SSD, 32 GiB | 1 | ~$5.00 | Included approximate |
| Azure Cosmos DB (MongoDB API) | Serverless | 1 | ~$10.00 | Pay-per-request; dev-level estimated |
| Azure Cache for Redis | Basic, C0 | 1 | ~$12.00 | 250 MB; dev tier |
| Log Analytics Workspace | Per GB | 1 | ~$5.00 | 1 GB/day ingestion estimate |
| Azure Monitor | — | 1 | ~$2.00 | Metrics and alerts (basic) |
| Private Endpoint | Standard | 2 | ~$10.00 | Per hour + data processing |
| Private DNS Zone | — | 1 | ~$0.50 | Per zone + queries |
| Azure Blob Storage (TF state) | Standard | 1 | ~$1.00 | Minimal state storage |
| **DEV subtotal** | | | **~$121.00** | |

---

## 3. QA Environment — Estimated Monthly Cost

| Component | SKU / Tier | Qty | Est. Monthly Cost | Notes |
|-----------|-----------|-----|-------------------|-------|
| AKS worker nodes | Standard_B2s | 2 | ~$90.00 | HA for QA |
| MySQL Flexible Server | General Purpose, D2s | 1 | ~$90.00 | 2 vCores, 8 GiB RAM |
| Cosmos DB | Serverless | 1 | ~$15.00 | Higher request volume |
| Redis Cache | Basic, C1 | 1 | ~$25.00 | 1 GB |
| ACR | Basic | 1 | ~$5.00 | Shared with dev or separate |
| Key Vault | Standard | 1 | ~$3.00 | |
| Log Analytics | Per GB | 1 | ~$10.00 | 2 GB/day |
| AKS control plane | Free | 1 | $0.00 | |
| Misc (VNet, NSG, storage, monitoring) | — | — | ~$10.00 | |
| **QA subtotal** | | | **~$248.00** | |

---

## 4. PROD Environment — Estimated Monthly Cost

| Component | SKU / Tier | Qty | Est. Monthly Cost | Notes |
|-----------|-----------|-----|-------------------|-------|
| AKS worker nodes | Standard_D4s_v3 | 4 | ~$560.00 | 4 vCPU, 16 GiB each; HA |
| MySQL Flexible Server | General Purpose, D4s_v3 | 1 | ~$250.00 | 4 vCores, 16 GiB RAM, HA optional |
| MySQL storage | Premium SSD, 128 GiB | 1 | ~$20.00 | |
| Cosmos DB (MongoDB API) | Serverless / Provisioned | 1 | ~$50.00 | Production request volume |
| Azure Cache for Redis | Standard, C3 | 1 | ~$130.00 | 4 GB, HA |
| ACR | Standard | 1 | ~$10.00 | Geo-replication optional extra |
| Key Vault | Standard | 1 | ~$5.00 | Higher operation volume |
| Log Analytics | Per GB | 1 | ~$50.00 | 5 GB/day ingestion |
| Azure Monitor + Alerts | — | 1 | ~$20.00 | |
| Private Endpoints | Standard | 4 | ~$20.00 | |
| Private DNS | — | 1 | ~$1.00 | |
| Azure Front Door / App Gateway | Standard | 1 | ~$60.00 | WAF optional, adds cost |
| Blob Storage (backups, logs) | Standard | 1 | ~$10.00 | |
| **PROD subtotal** | | | **~$1,186.00** | |

---

## 5. Cost-Saving Recommendations

| Area | Recommendation | Estimated Savings |
|------|---------------|-------------------|
| AKS dev nodes | Use Azure Spot instances for dev/QA worker nodes | 50–60% on compute |
| MySQL dev | Use Burstable tier (B1ms) for dev only | Already reflected |
| Cosmos DB | Use Serverless tier; avoid provisioned RU unless steady high throughput | Up to 90% for spiky workloads |
| Redis | Use Basic tier for dev/QA; Standard only for prod HA | Already reflected |
| AKS control plane | Free tier (already default) | $0 |
| Reserved Instances | 1-year reserved VM instances for prod nodes | ~30–40% on compute |
| Dev shutdown | Stop AKS node pool / dev VMs outside working hours | ~60% on dev compute |
| Log Analytics | Basic Logs tier; retain logs 7–30 days only | 30–50% |

---

## 6. Cost Monitoring

1. **Azure Cost Management:** Enable budgets and alerts at subscription level.
   - `az consumption budget create` — set monthly budget alerts.
2. **Azure Advisor:** Review cost recommendations monthly.
3. **Tagging:** All resources tagged with `Environment`, `Project`, `ManagedBy` for cost allocation.
4. **Review cadence:** Review actual vs. estimated monthly; adjust Terraform variables if over budget.

---

## 7. Variables to Set (via `terraform.tfvars` per environment)

| Variable | Example Dev Value | Example Prod Value |
|----------|-------------------|-------------------|
| `environment` | `dev` | `prod` |
| `location` | `eastus` | `eastus` |
| `aks_node_count` | `1` | `4` |
| `aks_vm_size` | `Standard_B2s` | `Standard_D4s_v3` |
| `mysql_sku_tier` | `Burstable` | `GeneralPurpose` |
| `mysql_sku_name` | `B1ms` | `D4s_v3` |
| `redis_sku_name` | `Basic` | `Standard` |
| `redis_capacity` | `0` (C0) | `3` (C3) |
| `cosmos_db_mode` | `Serverless` | `Serverless` or `Provisioned` |
| `acr_sku` | `Basic` | `Standard` |

---

## 8. Disclaimer

These are **estimates only**, based on public Azure list pricing as of 2026-12-17. Actual billing may differ. The user must:

1. Review Azure pricing calculator before creating resources: https://azure.microsoft.com/pricing/calculator/
2. Set budgets and alerts in Azure Cost Management.
3. Approve all resource creation before deployment (rule #8).
4. Never assume these estimates are binding quotes.

**Do not** run `terraform apply` or create Azure resources without explicit user approval.