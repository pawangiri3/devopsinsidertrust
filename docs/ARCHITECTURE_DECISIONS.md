# DevOpsInsiderTrust — Architecture Decision Records (ADRs)

**Repository:** `D:\Pawan_kumar\2026\future_project\devopsinsidertrust`
**Status:** Active — decisions recorded as phases complete
**Format:** Title · Status · Decision · Rationale · Consequences · Date

---

## ADR-001 — Database for flexible data (blood donation, help requests)

**Status:** Approved  
**Date:** 2026-12-17  
**Decision:** Azure Cosmos DB for MongoDB API  

**Rationale:**
- Single managed service on Azure; no MongoDB VMs to operate.
- Integrates with Azure Monitor, Key Vault, and Log Analytics.
- Serverless tier is cost-aware for dev/qa (2,000–3,000 members).
- Flexible schema suits blood donor profiles and help requests with varying attributes.

**Consequences:**
- Positive: Managed backups, geo-replication option, Azure-native monitoring.
- Negative: Vendor lock-in to Cosmos DB; query model differs from relational SQL; blood-donation-service currently uses MySQL locally (see ADR-006).
- Blood donation and assistance data stored in Cosmos DB in production; MySQL used locally for development parity.

---

## ADR-002 — Authentication provider

**Status:** Approved  
**Date:** 2026-12-17  
**Decision:** Azure AD B2C / Microsoft Entra External ID (OIDC)  

**Rationale:**
- Meets "Secure authentication and authorization" requirement.
- Supports self-service registration, MFA, conditional access.
- Integrates with Managed Identities and RBAC for service-to-service auth.
- Custom ASP.NET Core Identity coexists during migration; JWT issued by user-service for service-layer auth.

**Consequences:**
- Positive: Enterprise-grade identity, MFA, passwordless options, audit logs.
- Negative: Additional Azure AD B2C tenant configuration; OIDC federation setup required for GitHub Actions.
- Legacy custom identity (register/login/profile in user-service) remains for local dev and non-B2C deployments.

---

## ADR-003 — Payment provider

**Status:** Approved  
**Date:** 2026-12-17  
**Decision:** Stripe (payment gateway abstraction)  

**Rationale:**
- PCI-DSS scope reduction: Stripe handles card data; platform never stores raw card details.
- Webhook signature validation + idempotency keys implemented in fundraising-service.
- Refund and transaction status endpoints supported.

**Consequences:**
- Positive: PCI compliance offloaded, webhook idempotency, refund support.
- Negative: Stripe fees apply; requires Stripe API keys in Key Vault; sandbox mode for dev.

---

## ADR-004 — Voting approval threshold

**Status:** Approved  
**Date:** 2026-12-17  
**Decision:** 80% of **cast votes** (configurable via `Voting:ApprovalThresholdPercent`)  

**Rationale:**
- Requirement states "80% or greater approval threshold."
- Applied to cast votes (yes + no + abstain), not total eligible members — easier to reach and standard for community voting.
- Configurable so operators can tune per environment without code changes.
- Tie or below threshold → proposal rejected.

**Consequences:**
- Positive: Clear, auditable rule; configurable; documented.
- Negative: A proposal can pass with < 80% of eligible members if turnout is low — documented as known behavior.

---

## ADR-005 — Container orchestration

**Status:** Approved  
**Date:** 2026-12-17  
**Decision:** Azure Kubernetes Service (AKS)  

**Rationale:**
- Requirement explicitly states AKS as intended target.
- Compared with Azure Container Apps; AKS retained for workload control, Helm ecosystem, and node pool flexibility.
- Cost-aware: dev uses single node pool (Standard_B2s), prod uses zone-redundant node pools.

**Consequences:**
- Positive: Full K8s control, Helm deployments, HPA support, private cluster option.
- Negative: Higher operational overhead than Container Apps; node pool management required.

---

## ADR-006 — Local development data store for blood donation & assistance

**Status:** Approved  
**Date:** 2026-12-17  
**Decision:** MySQL for local development; Azure Cosmos DB for MongoDB API in production  

**Rationale:**
- Local Docker Compose uses MySQL for all services (simpler local dev, no Cosmos DB emulator needed for MySQL-compatible schemas).
- Production uses Cosmos DB for blood donation/help requests per ADR-001.
- Assistance service uses MySQL in both dev and prod (relational schema fits).
- Blood donation service abstracts data access so production can swap to Cosmos DB.

**Consequences:**
- Positive: Local dev is fast and free; production gets managed document store.
- Negative: Schema divergence risk between dev (MySQL) and prod (Cosmos DB); must maintain parity in service contracts/DTOs.

---

## ADR-007 — Cache layer

**Status:** Approved  
**Date:** 2026-12-17  
**Decision:** Azure Cache for Redis  

**Rationale:**
- Caching, rate-limit counters, session store.
- Cost-aware: Basic C0 for dev, Standard/Premium for prod.
- Unused in local Docker Compose until Redis credentials configured.

**Consequences:**
- Positive: Managed service, Azure Monitor integration, private endpoint support.
- Negative: Not used locally; feature flagged until Azure Redis is provisioned.

---

## ADR-008 — Secrets management

**Status:** Approved  
**Date:** 2026-12-17  
**Decision:** Azure Key Vault + Managed Identities  

**Rationale:**
- Zero secrets in source control; all connection strings, JWT keys, Stripe keys, SendGrid/Twilio keys in Key Vault.
- Services authenticate to Key Vault via user-assigned Managed Identities.
- Local dev uses environment variable placeholders (`${VAR:-default}`) from `.env` files (never committed).

**Consequences:**
- Positive: Secrets never in git, rotation support, audit logging via Key Vault.
- Negative: Local dev requires `.env` files; Key Vault access policies/RBAC must be configured per environment.

---

## ADR-009 — CI/CD platform

**Status:** Approved  
**Date:** 2026-12-17  
**Decision:** GitHub Actions with OIDC federation to Azure  

**Rationale:**
- No long-lived Azure client secrets in GitHub.
- OIDC federated credentials per environment (dev/qa/prod).
- Parallel workflows: PR validation, security scan, Terraform plan/apply, Docker build/push, K8s deploy.

**Consequences:**
- Positive: Secure, auditable, free for public repos, integrated with GitHub.
- Negative: Requires Azure AD app registration + federated identity credential setup per environment.

---

## ADR-010 — Notification service abstraction

**Status:** Approved  
**Date:** 2026-12-17  
**Decision:** Stub email service (dev) + disabled SMS service until credentials supplied  

**Rationale:**
- Email abstraction (`IEmailService`) with `StubEmailService` that logs instead of sending — safe for local dev.
- SMS (`ISmsService`) returns disabled until Twilio/SMS credentials supplied in Key Vault.
- All notification events persisted to `notification_events` table for audit/retry.

**Consequences:**
- Positive: No fake integrations; dev works without email credentials; production ready when credentials added.
- Negative: No actual emails sent in dev; SMS completely disabled until credentials configured.

---

## ADR-011 — Financial transparency data access

**Status:** Approved  
**Date:** 2026-12-17  
**Decision:** Public read-only financial reports aggregate totals without donor PII  

**Rationale:**
- Requirement: "Public financial transparency" + "Restricted access to sensitive donor information."
- Aggregated ledger endpoint returns totals by campaign/month; donor names/emails excluded.
- Detailed donor financial data requires ADMIN role.

**Consequences:**
- Positive: Public transparency without exposing donor PII; GDPR-aligned.
- Negative: Public reports are aggregated only; no per-donor public detail.

---

## Known Deviations from Documented Design

| Area | Documented | Implemented | Reason |
|------|-----------|-------------|--------|
| Blood donation DB | Cosmos DB (MongoDB API) | MySQL (dev) | Local dev simplicity; production uses Cosmos DB per ADR-001/006 |
| Rate limiting | Gateway-level + Redis | Not yet on register/login | Planned for Phase 9+ |
| Azure AD B2C | Primary auth | Custom Identity coexist | Migration path; B2C configured in prod |
