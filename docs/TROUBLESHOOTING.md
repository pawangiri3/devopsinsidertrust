# DevOpsInsiderTrust — Troubleshooting Guide

**Repository:** `D:\Pawan_kumar\2026\future_project\devopsinsidertrust`
**Status:** Phase 9+ — pending Azure DEV deployment

---

## 1. How to Use This Guide

1. Identify the affected component (frontend, API gateway, service, database, Kubernetes, Terraform).
2. Match the symptom to the sections below.
3. Follow the diagnostic commands and resolution steps.
4. If unresolved, escalate with: service name, environment, error message, and reproduction steps.

---

## 2. Local Development

### 2.1 Solution won't build

**Symptom:** `dotnet build DevOpsInsiderTrust.sln` fails.

**Diagnosis:**
```bash
cd D:\Pawan_kumar\2026\future_project\devopsinsidertrust
dotnet build DevOpsInsiderTrust.sln
```

**Common causes:**
- Missing .NET 8 SDK — run `dotnet --version` and confirm SDK 8.0.x is installed.
- NuGet package restore failure — run `dotnet restore DevOpsInsiderTrust.sln`.
- Connection string using localhost MySQL not running — verify Docker Compose MySQL is up.

**Resolution:** Install .NET 8 SDK, restore packages, start MySQL via `docker-compose up -d mysql`.

### 2.2 MySQL connection refused

**Symptom:** `A network-related or instance-specific error occurred while establishing a connection to SQL Server` / MySQL timeout.

**Diagnosis:**
```bash
docker ps | grep mysql
docker-compose logs mysql
```

**Resolution:**
- Start MySQL: `docker-compose up -d mysql`
- Verify port 3306 is mapped in `docker-compose.yml`.
- Check connection string in `appsettings.Development.json` uses `localhost:3306`.

### 2.3 JWT authentication fails locally

**Symptom:** Login returns 401 or token validation fails.

**Diagnosis:**
- Check `Jwt:Key` is at least 32 characters in `appsettings.Development.json`.
- Verify issuer/audience match between `JwtTokenService` and authentication config.
- Check token expiry (30 minutes default).

**Resolution:** Set a strong `Jwt:Key` (32+ chars) via environment variable; never commit it.

### 2.4 Frontend dev server won't start

**Symptom:** `npm run dev` fails or Vite can't resolve.

**Diagnosis:**
```bash
cd frontend
npm install
npm run dev
```

**Resolution:** Ensure Node.js 20+ is installed; delete `node_modules` and `package-lock.json`, then `npm install`.

---

## 3. API Gateway (YARP)

### 3.1 Route returns 502 Bad Gateway

**Symptom:** Gateway returns 502 when calling a backend service.

**Diagnosis:**
- Verify the backend service is running and reachable.
- Check `appsettings.json` `ReverseProxy:Routes` cluster addresses match service URLs.
- Confirm service health endpoint: `curl http://<service>:<port>/health`

**Resolution:** Fix cluster address in gateway config; restart backend service.

### 3.2 CORS blocked

**Symptom:** Browser blocks cross-origin requests from frontend.

**Diagnosis:** Check `CorsPolicy` configuration in `Program.cs` of api-gateway.

**Resolution:** Add frontend origin to allowed CORS origins; never use `AllowAnyOrigin()` with credentials in production.

---

## 4. User Service

### 4.1 Registration/login returns 500

**Symptom:** `POST /api/v1/users/register` or `/login` returns 500.

**Diagnosis:**
- Check `UserDbContext` can connect to MySQL.
- Verify migrations applied: `dotnet ef database update` (or ensure startup applies migrations).
- Check `Jwt:Key` is configured and >= 32 chars.

**Resolution:** Apply migrations; configure JWT key; check application logs.

### 4.2 Refresh token rotation not working

**Symptom:** `/refresh` returns 401 after token rotation.

**Diagnosis:**
- Verify old refresh token is marked revoked in `RefreshTokenDbContext`.
- Confirm new token pair issued with new refresh token.
- Check `TokenController` has `[ApiController]` only once (avoid duplicate attribute).

**Resolution:** Ensure refresh token is stored and revoked correctly; check controller attributes.

---

## 5. Fundraising Service

### 5.1 Stripe webhook returns 400

**Symptom:** Stripe webhook endpoint returns 400 Bad Request.

**Diagnosis:**
- Verify `Stripe:WebhookSecret` matches Stripe Dashboard webhook secret.
- Confirm raw request body is used for signature validation (not parsed JSON).
- Check webhook endpoint URL in Stripe Dashboard is publicly reachable.

**Resolution:** Configure webhook secret in Key Vault; validate signature on raw body.

### 5.2 Donation idempotency failure

**Symptom:** Same donation processed twice.

**Diagnosis:** Check idempotency key stored per donation in `DonationsController`.

**Resolution:** Ensure idempotency key is generated client-side and checked server-side before processing.

### 5.3 Financial transparency endpoint returns empty

**Symptom:** `GET /api/v1/financial/reports` returns zero totals.

**Diagnosis:** Verify donations exist with `Status = Completed` and amounts recorded in `FinancialLedger`.

**Resolution:** Seed or verify donation data; ensure only completed donations count.

---

## 6. Voting Service

### 6.1 Vote rejected — threshold not met

**Symptom:** Proposal remains "Open" even after many votes.

**Diagnosis:** Check `Voting:ApprovalThresholdPercent` (default 80% of cast votes). Threshold is configurable.

**Resolution:** Adjust threshold in appsettings; verify votes counted are "cast votes" (not eligible members).

### 6.2 Duplicate vote allowed

**Symptom:** Same member votes twice on same proposal.

**Diagnosis:** Verify unique constraint on `(MemberId, ProposalId)` in `VoteProposals`/`Votes` tables.

**Resolution:** Add unique index via migration if missing.

---

## 7. Blood Donation Service

### 7.1 Geo-distance search returns no results

**Symptom:** `GET /api/v1/blood/donors/search` returns empty.

**Diagnosis:**
- Verify donor has `LocationSharingConsent = true`.
- Verify blood group and availability filters match donor data.
- Check distance calculation logic (Haversine or SQL spatial).

**Resolution:** Ensure donors opt into location sharing; adjust search radius.

### 7.2 Invalid blood group rejected

**Symptom:** `POST /api/v1/blood/donors/profile` returns 400 for blood group.

**Diagnosis:** Valid groups: `A+, A-, B+, B-, O+, O-, AB+, AB-`.

**Resolution:** Use one of the 8 valid blood group values.

---

## 8. Assistance Service

### 8.1 Volunteer assignment returns 403

**Symptom:** Non-admin user cannot assign volunteers.

**Diagnosis:** `VolunteerAssignmentsController` requires `ADMIN` or `MODERATOR` role.

**Resolution:** Caller must have admin/moderator role; verify JWT role claim.

### 8.2 Help request stuck in "Pending"

**Symptom:** Request never transitions to "Approved" or "Rejected".

**Diagnosis:** Admin review endpoint not called: `POST /api/v1/help/requests/{id}/review`.

**Resolution:** Admin must review and approve/reject the request.

---

## 9. Notification Service

### 9.1 Email not sent (stub mode)

**Symptom:** `POST /api/v1/notifications/test-email` returns 200 but no email arrives.

**Diagnosis:** Email is stubbed in development (no real provider configured).

**Resolution:** Configure SendGrid/SMTP credentials in Azure Key Vault; enable real email provider.

### 9.2 SMS disabled

**Symptom:** SMS endpoint returns "disabled" or 501.

**Diagnosis:** SMS integration is intentionally disabled until Twilio credentials supplied.

**Resolution:** Add Twilio credentials to Key Vault; enable SMS provider via config.

---

## 10. Kubernetes / AKS

### 10.1 Pods in CrashLoopBackOff

**Symptom:** `kubectl get pods -n dev` shows CrashLoopBackOff.

**Diagnosis:**
```bash
kubectl logs <pod> -n dev --previous
kubectl describe pod <pod> -n dev
```

**Common causes:**
- Missing environment variables (JWT key, connection strings).
- Wrong container image tag.
- Database not reachable from cluster.

**Resolution:** Check Helm values, secrets, and image tags; verify database connectivity.

### 10.2 Service unreachable via Ingress

**Symptom:** `curl https://<domain>/api/...` times out or 502.

**Diagnosis:**
```bash
kubectl get ingress -n dev
kubectl get service -n dev
kubectl get endpoints -n dev
```

**Resolution:** Verify Ingress points to correct service; service endpoints exist; DNS resolves to ingress IP.

### 10.3 Helm install fails

**Symptom:** `helm upgrade --install` errors.

**Diagnosis:**
```bash
helm lint ./chart-name
helm install --dry-run --debug ./chart-name
```

**Resolution:** Fix template errors in values.yaml; ensure required values are set.

---

## 11. Terraform

### 11.1 `terraform init` fails

**Symptom:** Backend or provider initialization error.

**Diagnosis:**
- Verify Azure CLI logged in: `az account show`.
- Check `backend.tf` storage account and container exist.
- Verify provider version constraints in `.terraform-version` and `required_providers`.

**Resolution:** Re-login with `az login`; create storage account for remote state; fix provider versions.

### 11.2 `terraform apply` fails on resource conflict

**Symptom:** Resource already exists error.

**Diagnosis:** Resource was created outside Terraform or state is out of sync.

**Resolution:** Import existing resource into state (`terraform import`) or remove manually created resource. Never run `terraform apply -target` to force around conflicts.

### 11.3 Storage module `storage_mb` diagnostic

**Symptom:** Terraform plan/apply warns about `storage_mb` attribute in `azurerm_mysql_flexible_server`.

**Diagnosis:** Provider version mismatch (azurerm 3.85.0) — `storage_mb` may be deprecated/renamed.

**Resolution:** Check provider release notes; update `azurerm` version in `required_providers`; use `storage_gb` if applicable.

---

## 12. CI/CD (GitHub Actions)

### 12.1 OIDC login to Azure fails

**Symptom:** Workflow fails at `azure/login` with OIDC error.

**Diagnosis:**
- Verify federated identity credential exists in Azure AD app registration.
- Check `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` GitHub variables.
- Confirm subject matches `repo:<org>/<repo>:ref:refs/heads/main`.

**Resolution:** Recreate federated credential; verify GitHub repo variables.

### 12.2 ACR push fails

**Symptom:** Docker push to ACR unauthorized.

**Diagnosis:**
- Verify `ACR_LOGIN_SERVER` variable set.
- Confirm service principal has `AcrPush` role on ACR.

**Resolution:** Assign `AcrPush` role to federated identity; retry.

---

## 13. Security

### 13.1 Secret detected in commit

**Symptom:** TruffleHog or secret scan flags a commit.

**Diagnosis:** Check commit for hardcoded passwords, API keys, JWT keys.

**Resolution:** Remove secret from code; rotate the exposed secret; use Azure Key Vault / environment variables instead.

### 13.2 Rate limiting missing on login/register

**Symptom:** Brute-force possible on auth endpoints.

**Diagnosis:** Check `UsersController` for rate limiting middleware.

**Resolution:** Implement rate limiting on `/register` and `/login` (Phase 9+ task — see IMPLEMENTATION_PROGRESS.md).

---

## 14. Escalation

When opening a support issue, include:
1. Component / service name
2. Environment (dev / qa / prod / local)
3. Exact error message and stack trace
4. Steps to reproduce
5. `kubectl logs` or `dotnet build` output
6. Timestamp (UTC)

Do **not** include secrets, connection strings, or JWT tokens in escalation.