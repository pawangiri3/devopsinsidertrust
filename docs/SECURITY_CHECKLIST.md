# DevOpsInsiderTrust — Security Checklist

**Status:** Phase 4 — Security & Existing Code Cleanup  
**Repository:** `D:\Pawan_kumar\2026\future_project\devopsinsidertrust`

---

## 1. Secrets & Configuration

| # | Check | Status | File(s) | Notes |
|---|-------|--------|---------|-------|
| 1 | No hardcoded passwords in appsettings files | ✅ Done | `services/user-service/appsettings.Development.json`, `appsettings.json` | Replaced with env var placeholders |
| 2 | No hardcoded DB passwords in docker-compose | ✅ Done | `deployment/docker/docker-compose.yml` | Uses `${VAR:-default}` |
| 3 | No hardcoded JWT key in code | ✅ Done | `services/user-service/appsettings.Development.json` | Env var placeholder |
| 4 | `.gitignore` covers .NET, Node, Terraform, IDE, `.env` | ✅ Done | `.gitignore` | Added bin/, obj/, .terraform/, *.tfstate*, node_modules/, .env |
| 5 | No secrets committed to git history | ⚠️ Verify | — | Run `git log -p --all` to scan |
| 6 | `.env.example` template provided | ⬜ Pending | — | Create for local dev |

---

## 2. Authentication & Authorization

| # | Check | Status | File(s) | Notes |
|---|-------|--------|---------|-------|
| 7 | JWT key minimum 32 chars enforced | ✅ Done | `services/user-service/Program.cs` | Validation at startup |
| 8 | JWT full token validation (issuer, audience, lifetime, signing key) | ✅ Done | `services/user-service/Program.cs` | HS256, 30-min expiry |
| 9 | Password hashing via ASP.NET Core PasswordHasher | ✅ Done | `services/user-service/UsersController.cs` | Existing |
| 10 | Role-based authorization (MEMBER, DONOR, ADMIN, MODERATOR) | ✅ Done | `services/user-service/Program.cs` | AddAuthorization configured |
| 11 | Refresh token rotation + revocation | ⬜ Pending | `services/user-service/` | Needs implementation |
| 12 | CORS policy configured | ✅ Done | `services/user-service/Program.cs` | `DevOpsInsiderTrustCors` |
| 13 | HTTPS redirection in non-dev | ✅ Done | `services/user-service/Program.cs` | Existing |

---

## 3. Input Validation & Error Handling

| # | Check | Status | File(s) | Notes |
|---|-------|--------|---------|-------|
| 14 | Global exception handler with RFC 7807 problem details | ✅ Done | `services/user-service/Program.cs` | Middleware added |
| 15 | Consistent error response shape | ✅ Done | `services/user-service/Program.cs` | Problem details + traceId |
| 16 | Data annotation validation on DTOs | ✅ Done | `services/user-service/Dtos/AuthDtos.cs` | Required, MinLength |
| 17 | Correlation ID propagation | ✅ Done | `services/user-service/Program.cs` | X-Correlation-ID middleware |

---

## 4. Network & Transport

| # | Check | Status | File(s) | Notes |
|---|-------|--------|---------|-------|
| 18 | API base URL from env var (frontend) | ✅ Done | `frontend/src/App.tsx` | `VITE_API_BASE_URL` |
| 19 | Gateway destination from env var | ✅ Done | `api-gateway/appsettings.json` | `USERS_SERVICE_URL` |
| 20 | YARP reverse proxy configured | ✅ Done | `api-gateway/Program.cs`, `appsettings.json` | Existing |

---

## 5. Container & Infrastructure

| # | Check | Status | File(s) | Notes |
|---|-------|--------|---------|-------|
| 21 | Docker Compose uses env vars for credentials | ✅ Done | `deployment/docker/docker-compose.yml` | No hardcoded passwords |
| 22 | Multi-stage Dockerfiles | ⬜ Pending | — | Phase 7 |
| 23 | Non-root containers | ⬜ Pending | — | Phase 7 |
| 24 | Health/liveness/readiness probes | ⬜ Pending | — | Phase 7 |
| 25 | Terraform remote state backend | ⬜ Pending | `infrastructure/terraform/` | Phase 5 |
| 26 | Azure Key Vault integration | ⬜ Pending | — | Phase 5/9 |
| 27 | Managed Identities for service auth | ⬜ Pending | — | Phase 5/9 |

---

## 6. Observability & Audit

| # | Check | Status | File(s) | Notes |
|---|-------|--------|---------|-------|
| 28 | Health check endpoint (`/health`) | ✅ Done | `services/user-service/Program.cs` | Existing |
| 29 | Structured logging | ⬜ Partial | `services/user-service/Program.cs` | Default ASP.NET logging |
| 30 | Audit events for auth actions | ⬜ Pending | `services/user-service/` | Needs implementation |

---

## 7. Pre-Deployment Verification

| # | Check | Command | Status |
|---|-------|---------|--------|
| 31 | Scan for hardcoded secrets | `git log -p --all \| grep -iE 'password|secret|api.?key|jwt'` | ⬜ Pending |
| 32 | Build backend | `dotnet build services/user-service/UserService.csproj` | ⬜ Pending |
| 33 | Build frontend | `cd frontend && npm ci && npm run build` | ⬜ Pending |
| 34 | Run tests | `dotnet test` | ⬜ Pending |
| 35 | Validate Terraform | `terraform fmt -check && terraform validate` | ⬜ Pending |

---

## 8. Items Requiring User Input

- Azure subscription ID, tenant ID, and target region
- Key Vault name and access policy
- Payment gateway (Stripe) API keys and webhook secret
- Email provider credentials (SendGrid/SMTP)
- Domain name and DNS configuration
- Voting threshold configuration (80% of cast votes vs eligible members)

---

## Security Warning

Never commit real secrets, passwords, API keys, JWT signing keys, or Terraform state files to version control. Use Azure Key Vault with Managed Identities for production secrets. The `.env.*` placeholders in `appsettings.Development.json` are for local development only and must be replaced with Key Vault references before any Azure deployment.
