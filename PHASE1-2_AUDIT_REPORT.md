# DevOpsInsiderTrust Sprint 1 — Repository Discovery & Implementation Audit

**Prepared by:** Claude Code (Principal Solution Architect)  
**Repository:** `D:\Pawan_kumar\2026\future_project\devopsinsidertrust`  
**Branch:** `main`  
**Status:** Phase 1 discovery + Phase 2 audit complete (read-only, no files modified)

---

## Executive Summary

The `devopsinsidertrust` repository is a Sprint 1 starter scaffold for a secure community fundraising / blood-donation platform. It contains a minimal working vertical slice:

- **Frontend:** React + TypeScript + Vite single page (register / login / profile)
- **API Gateway:** ASP.NET Core 8 with YARP reverse proxy (routes only `/api/v1/users` to `user-service`)
- **Backend:** .NET 8 ASP.NET Core microservice (`user-service`) with MySQL via EF Core Pomelo, JWT authentication, register/login/me endpoints
- **Tests:** One XUnit smoke test (`Assert.True(true)`)
- **IaC:** Empty Terraform module/environment directories (`modules/`, `environments/dev`, `staging`, `prod`) — zero `.tf` files
- **CI/CD:** One GitHub Actions workflow (`ci.yml`) that builds back end and front end only
- **Local infra:** `docker-compose.yml` with MySQL 8.0 + Redis 7-alpine (hardcoded passwords)
- **Bootstrap:** `setup-devopsinsidertrust.ps1` that regenerated the starter content

**Overall maturity:** Sprint 1 "hello-world" level. Authentication, gateway routing, and local dev flow work end-to-end, but none of the core platform features (fundraising, blood donation, community voting, financial transparency, payment integration) exist yet. Terraform infrastructure is entirely absent. CI/CD lacks security scanning, Docker builds, ACR push, Terraform apply, and Kubernetes deployment.

No files were created, modified, or deleted during this audit.

---

## Existing Repository Structure

```
devopsinsidertrust/
├── .github/
│   └── workflows/
│       └── ci.yml                            # Build & test only (backend + frontend)
├── .gitignore                              # Node/Angular-oriented, missing .NET/terraform ignores
├── DevOpsInsiderTrust.sln                  # VS solution: UserService, ApiGateway, UserService.Tests
├── DevOpsInsiderTrust_Sprint1_Starter.zip  # Copy of starter bundle
├── install.sh                              # Unrelated third-party script (FreeLLMAPI installer)
├── LICENSE                                 # MIT
├── README.md                               # Sprint 1 local-run instructions
├── setup-devopsinsidertrust.ps1            # Bootstrap script (regenerates starter files)
│
├── api-gateway/                            # YARP reverse proxy (.NET 8)
│   ├── Program.cs
│   ├── appsettings.json                    # Routes /api/v1/users -> localhost:5001
│   ├── appsettings.Development.json
│   ├── ApiGateway.csproj
│   └── Properties/launchSettings.json
│
├── deployment/
│   └── docker/
│       └── docker-compose.yml              # MySQL 8.0 + Redis 7-alpine (hardcoded creds)
│
├── docs/
│   ├── API/                                # EMPTY
│   ├── database/                           # EMPTY
│   ├── HLD/                                # EMPTY
│   └── security/                           # EMPTY
│
├── frontend/                               # React 19 + TypeScript + Vite
│   ├── package.json / package-lock.json
│   ├── vite.config.ts, tsconfig*.json, .oxlintrc.json
│   ├── src/
│   │   ├── App.tsx                         # Register/login/profile page
│   │   ├── App.css, index.css, main.tsx
│   │   ├── index.html
│   │   └── assets/ (hero.png, react.svg, vite.svg)
│   ├── public/ (favicon.svg, icons.svg)
│   └── dist/ (built output)
│
├── infrastructure/
│   └── terraform/
│       ├── modules/                        # EMPTY
│       └── environments/
│           ├── dev/                        # EMPTY
│           ├── staging/                    # EMPTY
│           └── prod/                       # EMPTY
│
├── services/
│   └── user-service/                       # ASP.NET Core 8 microservice
│       ├── Program.cs                      # DI, EF Core MySQL, JWT auth, health checks
│       ├── UserService.csproj
│       ├── appsettings.json / appsettings.Development.json
│       ├── Properties/launchSettings.json
│       ├── UserService.http
│       ├── Controllers/UsersController.cs  # register, login, me, health-auth
│       ├── Data/UserDbContext.cs           # users table (EF Core, MySQL)
│       ├── Models/ApplicationUser.cs
│       ├── Dtos/AuthDtos.cs
│       └── Security/JwtTokenService.cs     # JWT creation (HS256, 30-min expiry)
│
└── tests/
    └── UserService.Tests/
        ├── UnitTest1.cs                    # Smoke test: Assert.True(true)
        └── UserService.Tests.csproj
```

**Current branch:** `main` (one commit: `7e6b88f Initial commit`).  
**Modified vs HEAD:** `README.md` (staged but uncommitted).  
**Untracked:** `.github/`, `DevOpsInsiderTrust.sln`, `DevOpsInsiderTrust_Sprint1_Starter.zip`, `DevOpsInsiderTrust_Sprint1_Starter/`, `api-gateway/`, `deployment/`, `frontend/`, `install.sh`, `setup-devopsinsidertrust.ps1`, `services/`, `tests/` — effectively everything except the initial commit baseline.

---

## Phase 2 — Current Implementation Audit

### Completed Features

| Area | Feature | Status | Notes |
|------|---------|--------|-------|
| Auth | User registration (email/phone unique) | ✅ Implemented | `UsersController.Register` |
| Auth | User login with JWT | ✅ Implemented | HS256, 30-min expiry, role claim |
| Auth | Authenticated profile (`/me`) | ✅ Implemented | `[Authorize]` + JWT Bearer |
| Gateway | YARP reverse proxy | ✅ Implemented | Routes `/api/v1/users/*` → user-service:5001 |
| Gateway | Health endpoint | ✅ Implemented | `/health` |
| User service | Health endpoint | ✅ Implemented | `/health` + EF Core DbContext check |
| User service | MySQL persistence | ✅ Implemented | EF Core + Pomelo, `users` table |
| User service | Password hashing | ✅ Implemented | ASP.NET Core `PasswordHasher` |
| Frontend | Register / Login / Profile UI | ✅ Implemented | React + Vite, token in `localStorage` |
| Frontend | API base URL | ⚠️ Hardcoded | `http://localhost:5000` (no env var) |
| Tests | XUnit project wired to solution | ✅ Implemented | One smoke test only |
| CI | dotnet build + test | ✅ Implemented | GitHub Actions `ci.yml` |
| CI | Node build | ✅ Implemented | `npm ci` + `npm run build` |
| Local infra | MySQL + Redis via Docker Compose | ✅ Implemented | `deployment/docker/docker-compose.yml` |

### Partially Implemented Features

| Area | Gap | Details |
|------|-----|---------|
| Auth | JWT key management | `Jwt:Key` is a dev placeholder committed in `appsettings.Development.json` |
| Auth | Password policy | Only `MinLength(8)`; no complexity, no lockout, no MFA |
| Auth | Refresh tokens / token revocation | Absent |
| Auth | Role-based authorization | `Role` field exists on `ApplicationUser` but no `[Authorize(Roles=...)]` usage anywhere |
| Gateway | Only one route | Only `/api/v1/users` proxied; no auth termination, no rate limiting, no other service routes |
| Gateway | Production destination | Points to `localhost:5001` (dev only) |
| Database | Single MySQL only | No MongoDB/Cosmos for blood donation / help requests |
| Caching | Redis defined but unused | Compose runs Redis; no service code references it |
| Frontend | Hardcoded API URL | No environment-based configuration |

### Missing Features (per project objective)

| Domain | Missing |
|--------|---------|
| Fundraising | No campaign / donation service; no payment integration |
| Blood donation | No blood-donation records; no MongoDB/Cosmos DB service |
| Community assistance / voting | No voting service; no 80% threshold logic |
| Financial transparency | No financial-records service; no public ledger UI |
| Microservices | Only `user-service` exists; no fundraising, voting, donation, or notification services |
| Communication | No service-to-service communication pattern (HTTP client, event bus, etc.) |
| Terraform | Zero `.tf` files; no modules for RG, VNet, AKS, ACR, Key Vault, MySQL, Cosmos, Redis, Log Analytics |
| Kubernetes | No manifests, Helm charts, or AKS configuration |
| Container registry | No Dockerfiles; no ACR integration |
| Secrets management | No Azure Key Vault integration; secrets in appsettings files |
| Monitoring | No Azure Monitor / Log Analytics wiring; no app instrumentation beyond basic health checks |

### Broken Configurations & Issues

| # | Issue | Severity |
|---|-------|----------|
| 1 | **Hardcoded secrets** in `appsettings.Development.json` (MySQL password `devopspass`, root password `devopsrootpass`, JWT key `DEV_ONLY...`) | High |
| 2 | **Hardcoded secrets** in `docker-compose.yml` (`MYSQL_PASSWORD`, `MYSQL_ROOT_PASSWORD`) | High |
| 3 | `.gitignore` lacks .NET (`bin/`, `obj/`, `*.user`) and Terraform (`.terraform/`, `*.tfstate*`) ignores | Medium |
| 4 | Frontend API URL hardcoded to `localhost:5000` | Medium |
| 5 | `install.sh` is an unrelated third-party script (FreeLLMAPI) — likely accidentally committed | Low |
| 6 | `DevOpsInsiderTrust_Sprint1_Starter.zip` + extracted folder are redundant artifacts in repo root | Low |
| 7 | CI workflow runs on `main` and `develop` but no `develop` branch exists | Low |
| 8 | No `dotnet test` coverage threshold; smoke test only | Medium |
| 9 | User service `Program.cs` calls `app.UseHttpsRedirection()` in non-dev only — fine for dev, but local URLs are HTTP | Low |

### Duplicate Files / Modules

- `DevOpsInsiderTrust_Sprint1_Starter.zip` + `DevOpsInsiderTrust_Sprint1_Starter/` duplicate the starter content already in the repo.
- `install.sh` and `setup-devopsinsidertrust.ps1` both attempt to bootstrap the project; `install.sh` is unrelated to this project.
- Terraform `modules/` and `environments/` directories exist but contain zero `.tf` files — the structure anticipates modules but nothing is implemented.

### Technical Debt

- Single `users` table only; no schema for donations, campaigns, votes, blood requests.
- No shared class library for DTOs/contracts between services.
- No Dockerfiles for any service.
- No OpenAPI/Swagger documents for inter-service contracts (Swagger is enabled only on user-service locally).
- No centralized logging, correlation IDs, or structured logging.
- No global exception handling in user-service (gateway has one).
- No input sanitization beyond data annotations.

### Security Gaps

| Gap | Detail |
|-----|--------|
| Secrets in source control | JWT key and DB passwords committed in appsettings files |
| No HTTPS enforcement locally | All local endpoints are HTTP |
| No CORS policy configured | Gateway/frontend same-origin in dev, but no CORS defined |
| No rate limiting | Gateway has no rate limiting / IP throttling |
| No MFA | Password-only auth |
| No token revocation | Stolen JWTs valid until expiry |
| No Key Vault | No Azure Key Vault integration |
| No managed identities | Services would run under connection strings with passwords |
| No private networking | Terraform absent; no VNet/NSG/private endpoints planned yet |
| Password policy weak | MinLength 8 only, no complexity requirements |
| Audit logging absent | No write-audit trail for financial/voting actions |

---

## Open Questions (need user input before Phase 3+)

1. **Azure subscription & environment targets** — Do you have an Azure subscription, tenant ID, and target regions for DEV/QA/PROD? Any existing resource groups or AKS clusters to reuse?
2. **Database choice for flexible data** — The stack lists MongoDB *or* Cosmos DB for help/blood-donation data. Which one do you prefer (or both)?
3. **Payment provider** — Which payment gateway for fundraising transparency (Stripe, Razorpay, PayPal, Azure Payment Services)? Needed before designing the financial-transparency service.
4. **Authentication provider** — Custom ASP.NET Core Identity (current) or Azure AD B2C / Microsoft Entra External ID?
5. **Domain name & SSL** — Do you have a custom domain and cert, or should we plan for Azure Front Door + managed certs?
6. **AKS vs ACA** — The stack says AKS, but for 2,000–3,000 members Azure Container Apps could be simpler. Confirm AKS is required.
7. **Voting threshold detail** — 80% approval: is that 80% of *cast votes* or 80% of *all members*? What happens on tie or below-threshold?
8. **Existing Terraform state backend** — Azure Blob Storage for remote state? Storage account name/container preferences?
9. **Team size & sprint length** — Needed to size the roadmap (I've assumed 2-week sprints).
10. **Compliance requirements** — GDPR, HIPAA (blood/health data), PCI-DSS (payments)? This affects encryption-at-rest and audit-log design.

---

## What This Audit Does NOT Cover (yet)

- Phase 3: Target architecture (frontend/gateway/microservices/databases/caching/communication/security)
- Phase 4: Terraform module design (RG, VNet, ACR, AKS, Key Vault, Managed Identities, Storage, DB services, Log Analytics, Private Endpoints)
- Phase 5: CI/CD pipeline design (GitHub Actions workflows)
- Phase 6: Sprint-wise implementation roadmap

These will be delivered only after your review and approval of this audit report.

Please review the findings above and let me know:
1. Whether the audit matches your understanding of the current state.
2. Answers to the open questions (especially Azure subscription, DB choice, payment provider, auth provider).
3. Whether to proceed to Phase 3 (target architecture) and beyond.