# DevOpsInsiderTrust — Target Architecture (Phase 3)

**Status:** Proposed (Phase 3 — pending implementation)  
**Stack:** React + TypeScript frontend · YARP API Gateway · .NET 8 ASP.NET Core microservices · MySQL · Cosmos DB (MongoDB API) · Redis · Azure AKS · Terraform · GitHub Actions · Azure Monitor

---

## 1. Architecture Diagram (Mermaid)

```mermaid
graph TB
    subgraph Client["Client Layer"]
        WEB[React + TypeScript SPA<br/>Vite dev / nginx prod]
        MOBILE[Mobile / Other Clients]
    end

    subgraph Edge["Edge & WAF (Azure Front Door)"]
        AFD[Azure Front Door<br/>WAF · SSL termination · Managed certs<br/>Rate limiting · DDoS protection]
    end

    subgraph Ingress["Ingress (AKS Ingress Controller - nginx)"]
        IG[Ingress<br/>TLS · Path-based routing]
    end

    subgraph Gateway["API Gateway Tier (YARP)"]
        GW[YARP Reverse Proxy<br/>Auth termination · Rate limiting · CORS<br/>Request routing · Health checks]
    end

    subgraph Services["Microservices Tier (AKS)"]
        US[user-service<br/>ASP.NET Core 8 · MySQL]
        FS[fundraising-service<br/>Campaigns · Donations · Stripe]
        VS[voting-service<br/>Community voting · 80% threshold]
        DS[blood-donation-service<br/>Blood requests · Cosmos DB]
        NS[notification-service<br/>Email · SMS · Push]
        AS[auth-service<br/>Azure AD B2C / Entra External ID]
    end

    subgraph Data["Data Tier"]
        MYSQL[(Azure MySQL Flexible Server<br/>Users · Financial records · Voting)]
        COSMOS[(Azure Cosmos DB<br/>MongoDB API · Blood donation · Help requests)]
        REDIS[(Azure Cache for Redis<br/>Session cache · Rate-limit counters)]
    end

    subgraph Security["Security & Identity"]
        KV[Azure Key Vault<br/>Secrets · Certificates · Keys]
        MI[Managed Identities<br/>Service-to-service auth]
        AAD[Microsoft Entra ID<br/>RBAC · Conditional access · MFA]
    end

    subgraph Observability["Observability"]
        LA[Log Analytics Workspace]
        AM[Azure Monitor<br/>Metrics · Alerts · Dashboards]
        AKSINS[Container Insights]
    end

    subgraph CI["CI/CD (GitHub Actions + ACR)"]
        GH[GitHub Actions<br/>Build · Test · Scan · Terraform · K8s]
        ACR[Azure Container Registry]
    end

    Client --> AFD
    AFD --> IG
    IG --> GW
    GW --> US
    GW --> FS
    GW --> VS
    GW --> DS
    GW --> NS
    GW --> AS

    US -.-> MYSQL
    FS -.-> MYSQL
    VS -.-> MYSQL
    DS -.-> COSMOS

    US -.-> REDIS
    FS -.-> REDIS
    VS -.-> REDIS
    DS -.-> REDIS
    NS -.-> REDIS

    US -.-> KV
    FS -.-> KV
    VS -.-> KV
    DS -.-> KV
    NS -.-> KV
    AS -.-> KV

    US -.-> MI
    FS -.-> MI
    VS -.-> MI
    DS -.-> MI
    NS -.-> MI
    AS -.-> MI

    US --> LA
    FS --> LA
    VS --> LA
    DS --> LA
    NS --> LA
    GW --> LA
    AFD --> LA

    LA --> AM
    AKSINS --> AM

    GH --> ACR
    ACR --> US
    ACR --> FS
    ACR --> VS
    ACR --> DS
    ACR --> NS
    ACR --> GW
    GH -->|Terraform apply| AZURE[Azure Resources]
```

**Legend:** `→` data/control flow · `-.->` data store access · `==>` infrastructure provisioning

---

## 2. Service Inventory & Responsibilities

| Service | Responsibility | Data Store | Auth | Exposure |
|---------|---------------|------------|------|----------|
| `user-service` | User registration, profile, authN/authZ | MySQL (`users` table) | JWT + Azure AD B2C | Internal via gateway |
| `fundraising-service` | Campaigns, donations, financial ledger | MySQL (`campaigns`, `donations`, `financial_records`) | JWT + Roles (ADMIN/DONOR) | Internal via gateway |
| `voting-service` | Community voting, 80% threshold enforcement | MySQL (`votes`, `proposals`) | JWT + Roles | Internal via gateway |
| `blood-donation-service` | Blood donation records, help requests | Cosmos DB (MongoDB API) | JWT | Internal via gateway |
| `notification-service` | Email/SMS/push notifications | Redis (queue-ish) + SendGrid/Twilio | Managed Identity | Internal only |
| `auth-service` | Azure AD B2C / Entra External ID orchestration | Entra ID | OIDC | Public (login callback) |
| `api-gateway` (YARP) | Request routing, auth termination, rate limiting, CORS | Redis (rate-limit counters) | Managed Identity → Key Vault | Public ingress |

---

## 3. Data Flow

### User Registration/Login
1. Client → Azure Front Door (WAF/SSL) → AKS Ingress → YARP gateway
2. YARP routes `/api/v1/auth/*` → `auth-service` (OIDC) or `/api/v1/users/*` → `user-service`
3. `user-service` validates via Entra ID / checks MySQL `users` table
4. JWT issued (signed with Key Vault key), returned to client
5. Client stores JWT, sends `Authorization: Bearer <token>` on subsequent calls

### Donation (Financial Transparency)
1. Client → gateway → `fundraising-service`
2. Service validates JWT role, writes `donation` + `financial_record` to MySQL
3. Stripe payment intent created; webhook confirms payment
4. `notification-service` sends receipt (async)
5. Public financial transparency endpoint serves aggregated ledger (read-only, cached in Redis)

### Community Voting (80% Threshold)
1. Client → gateway → `voting-service`
2. Service records vote in MySQL `votes` table
3. On proposal close: compute `approval % = yes_votes / cast_votes`
4. If `>= 80%` → proposal approved; else rejected; tie → below threshold (rejected)
5. Audit log entry written to MySQL (append-only) for compliance

### Blood Donation / Help Request (Flexible Schema)
1. Client → gateway → `blood-donation-service`
2. Service writes JSON document to Cosmos DB (MongoDB API)
3. Redis caches frequent queries (blood group availability by region)

---

## 4. Communication Patterns

| Pattern | Use Case | Technology |
|---------|----------|------------|
| Synchronous HTTP/REST | Client → gateway → service | YARP reverse proxy, HttpClient with Polly resilience |
| Async event-driven | Donation → notification, vote → audit | Azure Service Bus (optional, Phase 2) or in-process outbox |
| Caching | Session, rate limits, frequent lookups | Azure Cache for Redis |
| Secrets | Connection strings, JWT keys, Stripe keys | Azure Key Vault (referenced via Managed Identity) |
| Service identity | Service-to-service & service-to-Azure | Managed Identities (user-assigned per service) |

---

## 5. Security Model

- **Authentication:** Azure AD B2C / Microsoft Entra External ID (OIDC); legacy custom Identity coexist during migration
- **Authorization:** Role-based (`MEMBER`, `DONOR`, `ADMIN`, `MODERATOR`) via JWT claims + `[Authorize(Roles=...)]`
- **Secrets:** Zero secrets in source control; all in Azure Key Vault, accessed via Managed Identities
- **Networking:** VNet with private subnets, NSGs, Private Endpoints for MySQL/Cosmos DB/Redis/Key Vault/Storage
- **Transport:** TLS 1.2+ everywhere; Front Door managed certs; ingress TLS
- **Rate limiting:** Gateway-level + Redis-backed counters per IP/user
- **Audit logging:** Append-only audit table in MySQL for financial/voting writes; streamed to Log Analytics
- **Data privacy:** GDPR right-to-erasure scripts; PCI-DSS scope limited to Stripe (no card data stored)
- **MFA:** Entra Conditional Access / B2C MFA for admin operations

---

## 6. Service Dependencies

```
user-service       → MySQL, Redis, Key Vault, Managed Identity, Entra ID
fundraising-service→ MySQL, Redis, Key Vault, Stripe API, Managed Identity
voting-service     → MySQL, Redis, Key Vault, Managed Identity
blood-donation-svc → Cosmos DB, Redis, Key Vault, Managed Identity
notification-svc   → Redis, Key Vault (SendGrid/Twilio keys), Managed Identity
api-gateway        → Redis (rate limits), Key Vault, Managed Identity, YARP config
```

Startup order (init containers / readiness probes enforce):
1. Key Vault + Managed Identities (infrastructure, Terraform)
2. MySQL / Cosmos DB / Redis (data plane)
3. auth-service → user-service → fundraising-service → voting-service → blood-donation-service → notification-service → api-gateway

---

## 7. Non-Functional Requirements

| Requirement | Target |
|-------------|--------|
| Concurrent users | 2,000–3,000 community members |
| Voting threshold | 80% of cast votes |
| Availability | 99.9% (AKS multi-zone, zone redundancy) |
| RPO / RTO | RPO < 1 hr (MySQL automated backups), RTO < 4 hr |
| API latency | P95 < 200 ms (cached), < 500 ms (uncached) |
| Secrets rotation | Key Vault rotation every 90 days |
| Compliance | GDPR, PCI-DSS (via Stripe) |

---

## 8. Next Phase (Phase 4)

Reusable Terraform modules under `infrastructure/terraform/modules/` and environment workspaces under `infrastructure/terraform/environments/{dev,qa,prod}/`, detailed in `docs/TERRAFORM_DESIGN.md`.
