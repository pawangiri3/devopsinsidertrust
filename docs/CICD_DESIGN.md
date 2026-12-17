# DevOpsInsiderTrust — CI/CD Pipeline Design (Phase 5)

**Status:** Proposed (Phase 5 — pending implementation)  
**Platform:** GitHub Actions · Azure Container Registry (ACR) · Azure Kubernetes Service (AKS) · Azure Key Vault

---

## 1. Pipeline Overview

| Stage | Trigger | Jobs | Approval Gate |
|-------|---------|------|---------------|
| **CI: Build & Test** | push/PR to `main`, `develop` | dotnet build/test, npm build, lint, unit tests | No |
| **CI: Security Scan** | push/PR | SAST (CodeQL), secret scan (trufflehog/gitleaks), dependency scan (Dependabot/Retire.js), container scan (Trivy) | No |
| **CD: Docker Build & ACR Push** | push to `main`, `develop` | docker build per service, tag, push to ACR | No |
| **CD: Terraform Plan** | push/PR to `main`, `develop` | terraform fmt, validate, plan (per environment) | No |
| **CD: Terraform Apply** | merge to `main`/`develop` | terraform apply per environment | Yes (env approval) |
| **CD: K8s Deploy** | successful apply + image push | helm/kubectl deploy per service | Yes (env approval) |
| **CD: Smoke Test & Rollback** | post-deploy | smoke tests, health checks, rollback on failure | No |

---

## 2. Branch & Environment Mapping

| Branch | Environment | ACR Tag | Terraform Apply | K8s Deploy |
|--------|-------------|---------|-----------------|------------|
| `develop` | dev | `dev-<sha>` | Yes (auto, after PR merge) | Yes (auto) |
| `main` | qa → prod | `qa-<sha>` then `prod-<sha>` | Yes (manual approval per env) | Yes (manual approval per env) |
| PR branches | — | `pr-<number>-<sha>` | Plan only (no apply) | No |

Prod deployment requires separate manual approval after qa validation.

---

## 3. Workflow Files (Proposed)

### 3.1 `.github/workflows/ci.yml` — Build, Test, Security Scan
**Triggers:** `push`/`pull_request` to `main`, `develop`

Jobs:
1. **dotnet-build-test** — `dotnet restore`, `dotnet build`, `dotnet test` (user-service + all services), publish test results
2. **frontend-build** — `npm ci`, `npm run lint`, `npm run build`, `npm test` if configured
3. **sast-scan** — GitHub CodeQL analysis (C# + JavaScript/TypeScript)
4. **secret-scan** — gitleaks/trufflehog on repo contents
5. **dependency-scan** — Dependabot alerts + `dotnet list package --vulnerable`, `npm audit`
6. **container-scan** — Trivy scan of Dockerfiles/base images

All jobs run in parallel except security scans which can gate on build success.

### 3.2 `.github/workflows/cd-docker.yml` — Docker Build & ACR Push
**Triggers:** `push` to `main`, `develop`

Jobs (matrix across services: user-service, fundraising-service, voting-service, blood-donation-service, notification-service, api-gateway):
1. **docker-build-push** — Docker buildx build, tag `acrname.azurecr.io/<service>:<env>-<sha>`, push to ACR
2. **sbom-generate** — generate SBOM (Syft) and push as artifact

ACR login via Azure OIDC (federated identity credential — no client secret in GitHub secrets).

### 3.3 `.github/workflows/cd-terraform.yml` — Terraform Plan / Apply
**Triggers:** `push`/`pull_request` (plan only), `push` to `main`/`develop` (apply with approval)

Jobs per environment (dev, qa, prod):
1. **terraform-init** — `terraform init` with Azure Blob Storage backend
2. **terraform-fmt-validate** — `terraform fmt -check`, `terraform validate`
3. **terraform-plan** — `terraform plan -out=tfplan` (uploaded as workflow artifact)
4. **terraform-apply** — `terraform apply tfplan` — requires manual approval (environment protection rule)

OIDC login to Azure; no long-lived service principal secrets.

### 3.4 `.github/workflows/cd-k8s.yml` — Kubernetes Deployment
**Triggers:** `workflow_run` (after cd-terraform apply succeeds) or `repository_dispatch`

Jobs per environment:
1. **helm-deploy** — `helm upgrade --install` per service chart or `kubectl apply` kustomize manifests
2. **image-update** — update image tags in values.yaml / kustomize via `kustomize set image`
3. **smoke-test** — curl health endpoints, register/login smoke test through gateway
4. **rollback** — on failure: `helm rollback` or `kubectl rollout undo`, notify Slack/Teams

Ingress + certificates managed via cert-manager + Let's Encrypt (or Front Door managed certs).

### 3.5 `.github/workflows/cd-monitor-rollback.yml` — Monitoring & Rollback
**Triggers:** `schedule` (hourly), `workflow_dispatch`

Jobs:
1. **health-check** — query Azure Monitor / Application Insights for error rate, latency
2. **alert** — if error rate > threshold, create GitHub issue + notify channel
3. **rollback** — manual rollback trigger to previous stable image tag

---

## 4. Secrets & Credentials Management

| Secret | Source | Consumed By |
|--------|--------|-------------|
| Azure client ID / tenant / subscription | GitHub Environment secrets (OIDC preferred) | Terraform, kubectl, docker login |
| ACR pull secret | Azure AD service principal / managed identity | AKS |
| MySQL admin password | Azure Key Vault (referenced by Terraform, injected as K8s secret) | user-service, fundraising-service, voting-service |
| Cosmos DB connection string | Azure Key Vault | blood-donation-service |
| Redis access key | Azure Key Vault | all services |
| Stripe API key | Azure Key Vault | fundraising-service |
| JWT signing key | Azure Key Vault | user-service, api-gateway |
| SendGrid / Twilio key | Azure Key Vault | notification-service |

Kubernetes secrets created via `kubectl create secret generic` from Key Vault values, or via Azure Key Vault Controller for AKS (CSI driver) — secrets mounted as volumes, never in env vars in pod spec where avoidable.

---

## 5. Environment Protection Rules (GitHub)

- `dev`: no required reviewers, auto-deploy on merge to `develop`
- `qa`: 1 required reviewer (team lead), deploy on merge to `main`
- `prod`: 2 required reviewers (team lead + architect), separate `prod` environment with wait timer (e.g., 1 hour) after qa

---

## 6. Pipeline Diagram (Mermaid)

```mermaid
graph TD
    subgraph Triggers["Triggers"]
    PR[Pull Request]
    PUSH[Push to main/develop]
    end

    subgraph CI["CI Stage"]
    BUILD[dotnet build + test<br/>npm build + lint]
    SAST[CodeQL SAST]
    SECRET[Secret scan]
    DEP[Dependency scan]
    TRIVY[Container image scan]
    end

    subgraph CD1["CD: Docker + ACR"]
    DOCKER[Docker buildx build]
    PUSHACR[Push to ACR]
    end

    subgraph CD2["CD: Terraform"]
    INIT[terraform init]
    FMT[terraform fmt + validate]
    PLAN[terraform plan]
    APPROVE1{Environment<br>Approval?}
    APPLY[terraform apply]
    end

    subgraph CD3["CD: Kubernetes"]
    HELM[helm upgrade / kubectl apply]
    SMOKE[Smoke + health tests]
    APPROVE2{Env Approval?}
    end

    subgraph Ops["Operations"]
    MONITOR[Azure Monitor alerts]
    ROLLBACK[Rollback on failure]
    end

    PR --> CI
    PUSH --> CI
    CI --> CD1
    CD1 --> CD2
    CD2 --> APPROVE1
    APPROVE1 -->|yes| APPLY
    APPLY --> APPROVE2
    APPROVE2 -->|yes| HELM
    HELM --> SMOKE
    SMOKE -->|fail| ROLLBACK
    SMOKE -->|pass| MONITOR
    MONITOR -->|alert| ROLLBACK

    style APPROVE1 fill:#fff3e0
    style APPROVE2 fill:#fff3e0
    style ROLLBACK fill:#ffebee
```

---

## 7. Quality Gates

| Gate | Criteria | Failure Action |
|------|----------|----------------|
| Unit test coverage | ≥ 70% per service (dotnet coverlet / Jest) | Block merge |
| SAST | No new high-severity findings | Block merge |
| Secret scan | No secrets detected | Block push |
| Dependency scan | No critical/vulnerable packages | Warn (block in prod) |
| Container scan | No critical CVEs in image | Block ACR push |
| Terraform plan | No unplanned resource destruction | Require review |
| Smoke test | All health endpoints 200, login flow passes | Block deploy, auto-rollback |

---

## 8. Rollback Strategy

- **Application rollback:** `helm rollback <release> <revision>` or `kubectl rollout undo deployment/<service>` — reverts to previous image tag
- **Infrastructure rollback:** `terraform apply` with previous state version (Azure Blob Storage versioning) — only for breaking infra changes
- **Database rollback:** not automated — point-in-time restore from Azure MySQL backups (RPO < 1 hr)
- **Rollback trigger:** smoke test failure, error rate > 5%, manual trigger via `workflow_dispatch`

---

## 9. Risks & Open Questions

- **OIDC federation:** requires Azure AD app registration + federated identity credential per environment — setup not yet done
- **Helm charts:** none exist yet; need to create `helm/` or `k8s/` directory per service
- **ACR webhook:** should trigger K8s deploy on new image — optional enhancement
- **Database migrations:** EF Core migrations need to run as init container or separate job before deploy — not yet designed
- **Blue/green vs rolling:** rolling update default; prod may need blue/green via ingress weights — to be confirmed

---

## 10. Immediate Next Step

Create `.github/workflows/` pipeline files (`ci.yml`, `cd-docker.yml`, `cd-terraform.yml`, `cd-k8s.yml`) and per-service Helm charts/Kubernetes manifests under `deployment/k8s/` or `helm/`. This requires user approval before any files are created/modified.
