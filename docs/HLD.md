# DevOpsInsiderTrust — High-Level Design (HLD)

**Status:** Phase 3 — Proposed  
**Repository:** `D:\Pawan_kumar\2026\future_project\devopsinsidertrust`

---

## 1. System Context

DevOpsInsiderTrust serves ~2,000–3,000 community members. Users can register, donate to fundraising campaigns, request/offer blood donation, create and vote on community assistance proposals, and view public financial transparency reports.

---

## 2. Container / Deployment Diagram

```mermaid
graph TB
    subgraph Client["Client Layer"]
        WEB[React + TypeScript SPA]
    end

    subgraph Edge["Azure Front Door + WAF"]
        AFD[Front Door<br/>SSL · WAF · Rate limit]
    end

    subgraph AKS["Azure Kubernetes Service"]
        IG[Ingress Controller]
        GW[YARP API Gateway]
        
        subgraph Services["Microservices"]
            US[user-service]
            FS[fundraising-service]
            VS[voting-service]
            DS[blood-donation-service]
            NS[notification-service]
            AS[assistance-service]
        end
    end

    subgraph Data["Azure Data Services"]
        MYSQL[(Azure MySQL<br/>Flexible Server)]
        COSMOS[(Azure Cosmos DB<br/>MongoDB API)]
        REDIS[(Azure Cache for Redis)]
    end

    subgraph Security["Azure Security"]
        KV[Azure Key Vault]
        MI[Managed Identities]
        AAD[Microsoft Entra ID / B2C]
    end

    subgraph Observability["Azure Monitor"]
        LA[Log Analytics]
        AM[Azure Monitor]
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
    AS -.-> MYSQL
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
    AS --> LA
    GW --> LA
    AFD --> LA

    LA --> AM
```

---

## 3. Component Inventory

| Component | Type | Responsibility |
|-----------|------|----------------|
| user-service | ASP.NET Core 8 | Identity, registration, login, profile |
| fundraising-service | ASP.NET Core 8 | Campaigns, donations, Stripe integration |
| voting-service | ASP.NET Core 8 | Proposals, voting, 80% threshold |
| blood-donation-service | ASP.NET Core 8 | Donor registry, blood requests, matching |
| assistance-service | ASP.NET Core 8 | Help requests, volunteer assignment |
| notification-service | ASP.NET Core 8 | Email/SMS notifications |
| api-gateway | ASP.NET Core 8 + YARP | Request routing, auth termination |
| Azure MySQL | Managed DB | Relational + financial data |
| Azure Cosmos DB | Managed DB | Blood donation / help requests (flexible schema) |
| Azure Redis | Managed Cache | Session cache, rate-limit counters |
| Azure Key Vault | Secrets | JWT keys, connection strings, API keys |
| Azure Monitor | Observability | Metrics, logs, alerts |

---

## 4. Security Boundaries

- **Public zone:** Client → Front Door → Ingress (HTTPS only)
- **Internal zone:** Gateway → Services (mTLS or network-policy restricted)
- **Data zone:** Services → MySQL/Cosmos/Redis via Private Endpoints
- **Secret zone:** Key Vault accessed only via Managed Identities

---

## 5. Non-Functional Requirements

| Requirement | Target |
|-------------|--------|
| Concurrent users | 2,000–3,000 |
| Availability | 99.9% |
| Voting threshold | 80% of cast votes (configurable) |
| API P95 latency | < 200 ms cached |
| RPO | < 1 hour |
| RTO | < 4 hours |
