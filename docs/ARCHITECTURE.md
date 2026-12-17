# DevOpsInsiderTrust — Architecture

**Status:** Phase 3 — Target Architecture  
**Repository:** `D:\Pawan_kumar\2026\future_project\devopsinsidertrust`

---

## Overview

DevOpsInsiderTrust is a secure, scalable community platform for fundraising, blood donation, community assistance, community voting, and financial transparency. Built on a three-tier microservices architecture deployed to Azure AKS.

### Technology Stack

| Layer | Technology |
|-------|------------|
| Frontend | React 19 + TypeScript + Vite |
| API Gateway | ASP.NET Core 8 + YARP Reverse Proxy |
| Backend | ASP.NET Core 8 microservices |
| Relational DB | Azure Database for MySQL Flexible Server |
| Document DB | Azure Cosmos DB for MongoDB API |
| Cache | Azure Cache for Redis |
| Orchestration | Azure Kubernetes Service (AKS) |
| Container Registry | Azure Container Registry (ACR) |
| Secrets | Azure Key Vault + Managed Identities |
| Monitoring | Azure Monitor + Log Analytics |
| IaC | Terraform (reusable modules) |
| CI/CD | GitHub Actions with OIDC federation |

---

## Service Boundaries

| Service | Responsibility | Primary Data Store |
|---------|---------------|-------------------|
| user-service | Registration, login, profile, roles | MySQL |
| auth-service | Azure AD B2C / Entra External ID OIDC | Entra ID |
| fundraising-service | Campaigns, donations, Stripe payments | MySQL |
| voting-service | Proposals, voting, 80% threshold | MySQL |
| blood-donation-service | Donor registration, blood requests, matching | Cosmos DB |
| assistance-service | Help requests, volunteer assignment, status | MySQL |
| notification-service | Email/SMS/push notifications | Redis + external provider |
| api-gateway | YARP routing, auth termination, rate limiting | Redis |

---

## Data Flow (Key Paths)

```
Client → Azure Front Door → AKS Ingress → YARP Gateway → Service → Data Store
```

Each service owns its data schema. Cross-service communication is via synchronous HTTP (gateway) and asynchronous events (Service Bus, Phase 2).

---

## Security Model

- Authentication: Azure AD B2C / Entra External ID (OIDC)
- Authorization: Role-based (MEMBER, DONOR, ADMIN, MODERATOR)
- Secrets: Azure Key Vault, accessed via Managed Identities
- Networking: VNet, Private Endpoints, NSGs
- Transport: TLS 1.2+, HTTPS everywhere
- Audit: Append-only audit log for financial and voting actions

---

## Related Documents

- `docs/HLD.md` — High-Level Design
- `docs/LLD.md` — Low-Level Design (per service)
- `docs/TERRAFORM_DESIGN.md` — Terraform module design
- `docs/CICD_DESIGN.md` — CI/CD pipeline design
- `docs/TARGET_ARCHITECTURE.md` — Detailed target architecture with Mermaid diagrams
