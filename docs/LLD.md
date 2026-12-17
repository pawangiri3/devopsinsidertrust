# DevOpsInsiderTrust — Low-Level Design (LLD)

**Status:** Phase 3 — Proposed  
**Repository:** `D:\Pawan_kumar\2026\future_project\devopsinsidertrust`

---

## 1. user-service

### Responsibilities
- User registration (email/phone unique)
- Login with JWT access token + refresh token
- Profile retrieval and update
- Role-based authorization (MEMBER, DONOR, ADMIN, MODERATOR)
- Password policy enforcement
- Audit events for auth actions

### Database Schema (MySQL — `users` table)
| Column | Type | Constraints |
|--------|------|-------------|
| Id | CHAR(36) | PK |
| FullName | VARCHAR(150) | Required |
| Email | VARCHAR(254) | Required, Unique |
| Phone | VARCHAR(20) | Required, Unique |
| Group | VARCHAR(80) | Required |
| BloodGroup | VARCHAR(10) | Nullable |
| Address | VARCHAR(500) | Nullable |
| PasswordHash | VARCHAR(500) | Required |
| Role | VARCHAR(30) | Required, default "MEMBER" |
| CreatedAtUtc | DATETIME(6) | Required |
| UpdatedAtUtc | DATETIME(6) | Required |

### API Endpoints
| Method | Path | Auth | Description |
|--------|------|------|-------------|
| POST | /api/v1/users/register | No | Register new user |
| POST | /api/v1/users/login | No | Login, return JWT + refresh token |
| POST | /api/v1/users/refresh | No | Rotate refresh token |
| POST | /api/v1/users/revoke | Yes | Revoke refresh token |
| GET | /api/v1/users/me | Yes | Get current user profile |
| PUT | /api/v1/users/me | Yes | Update profile |
| GET | /api/v1/users/health | No | Health check |

### DTOs
- RegisterRequest, LoginRequest, UserResponse, LoginResponse (existing)
- RefreshRequest, RefreshResponse (new)
- RevokeRequest (new)

### Security
- Password hashing: ASP.NET Core PasswordHasher (BCrypt-compatible)
- JWT: HS256, 30-min expiry, key from Key Vault
- Refresh token: stored hashed in DB, rotation + revocation
- Rate limiting: per IP on register/login endpoints

---

## 2. fundraising-service

### Responsibilities
- Campaign creation, status, goals
- Donation recording
- Stripe payment abstraction (webhook validation, idempotency)
- Refund and transaction status
- Financial ledger for transparency

### Database Schema (MySQL)
| Table | Key Columns |
|-------|-------------|
| campaigns | Id, Title, Description, GoalAmount, CurrentAmount, Status, CreatedBy, CreatedAt |
| donations | Id, CampaignId, DonorId, Amount, Currency, Status, TransactionId, CreatedAt |
| financial_records | Id, Type, Amount, Description, ReferenceId, CreatedAt |
| payment_transactions | Id, StripePaymentIntentId, Amount, Status, WebhookProcessed, IdempotencyKey |

### API Endpoints
| Method | Path | Auth | Description |
|--------|------|------|-------------|
| POST | /api/v1/campaigns | ADMIN | Create campaign |
| GET | /api/v1/campaigns | No | List campaigns |
| GET | /api/v1/campaigns/{id} | No | Get campaign |
| POST | /api/v1/donations | MEMBER/DONOR | Create donation |
| POST | /api/v1/payments/webhook | No | Stripe webhook |
| GET | /api/v1/financial/reports | ADMIN | Financial transparency report |

---

## 3. voting-service

### Responsibilities
- Voting proposals
- Eligibility checks
- One vote per eligible member
- 80% approval threshold (configurable)
- Audit trail

### Threshold Logic
```
approval % = yes_votes / cast_votes
if approval % >= threshold (default 80%) → approved
else → rejected
```

Configurable via app setting `Voting:ApprovalThresholdPercent`.

---

## 4. blood-donation-service

### Responsibilities
- Donor registration with consent
- Blood group and availability
- Blood requests and matching
- Location-based search
- Contact privacy

### Database: Azure Cosmos DB for MongoDB API
Collections: `donors`, `blood-requests`, `donations`

---

## 5. assistance-service

### Responsibilities
- Help requests
- Request review and approval
- Volunteer assignment
- Status tracking
- Notifications

### Database Schema (MySQL)
| Table | Key Columns |
|-------|-------------|
| help_requests | Id, Title, Description, RequesterId, Status, AssignedVolunteerId, CreatedAt, UpdatedAt |
| request_updates | Id, RequestId, OldStatus, NewStatus, ChangedBy, ChangedAt |

---

## 6. notification-service

### Responsibilities
- Email notification abstraction (SendGrid/SMTP)
- Event-based architecture (subscribe to service events)
- Optional SMS (Twilio, disabled until credentials supplied)

---

## 7. api-gateway (YARP)

### Responsibilities
- Route requests to services
- Auth termination (validate JWT)
- Rate limiting (Redis-backed)
- CORS policy
- Security headers
- Health check aggregation

### Routes
| Path | Cluster |
|------|---------|
| /api/v1/users/* | user-service |
| /api/v1/auth/* | auth-service |
| /api/v1/campaigns/* | fundraising-service |
| /api/v1/donations/* | fundraising-service |
| /api/v1/votes/* | voting-service |
| /api/v1/blood/* | blood-donation-service |
| /api/v1/help/* | assistance-service |
| /api/v1/notifications/* | notification-service |
| /health | All (aggregated) |

---

## 8. Frontend (React + TypeScript + Vite)

### Configuration
- `VITE_API_BASE_URL` — environment variable (never hardcoded)
- Token storage: localStorage (migrate to httpOnly cookies in production)
- Axios/fetch with interceptors for auth header

### Pages
- Register, Login, Profile
- Campaigns, Donate
- Voting, Proposals
- Blood donation requests
- Help requests
- Financial transparency report (public)

---

## 9. Error Handling Pattern

All services return consistent error responses:
```json
{
  "type": "https://devopsinsidertrust.com/problems/validation-error",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "field": ["error message"] },
  "traceId": "correlation-id"
}
```

Correlation IDs propagated via `X-Correlation-ID` header across all service calls.

---

## 10. Health Checks

Each service exposes `/health` with:
- Liveness: process is alive
- Readiness: dependencies (DB, cache) reachable
- Startup: service is ready to accept traffic
