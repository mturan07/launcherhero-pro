# LauncherHero Pro

> An **enterprise-grade Modular Clean Architecture .NET 8 Web API** template — MFA, Refresh Token Rotation, Redis Rate Limiting, Outbox Pattern, Idempotency, Security Audit Logging, and full Docker orchestration.

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![Redis](https://img.shields.io/badge/Redis-7-DC382D?logo=redis&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-ready-2496ED?logo=docker&logoColor=white)
![License](https://img.shields.io/badge/license-MIT-green)

---

## What's Included

A production-ready API built on Modular Clean Architecture — each module owns its own Domain, Application, Infrastructure, and API layers. The Identity module ships with the full auth lifecycle: registration, email verification, login, MFA, session management, and token refresh.

| Feature | Details |
|---|---|
| **JWT Authentication** | Access token (15 min), HMAC-SHA256, strict `ClockSkew = Zero` |
| **Refresh Token Rotation** | Persisted, IP + UserAgent tracked, one-time-use rotation |
| **Multi-Factor Authentication** | TOTP via Otp.NET — setup, confirm, verify; QR-ready `otpauth://` URI |
| **Session Management** | Per-device sessions, Redis-backed validation cache, remote revocation |
| **Role-Based Authorization** | `user` and `admin` roles; `RequireUser` and `RequireAdmin` policies |
| **Outbox Pattern** | Domain events → `OutboxMessage` table → `OutboxProcessor` `BackgroundService` |
| **Idempotency** | `[Idempotent]` attribute, `IdempotencyMiddleware`, Redis-backed key store |
| **Redis Rate Limiting** | Sliding window limits per endpoint (Login 5/60s, Register 3/300s, Refresh 10/60s) |
| **Security Audit Log** | `security_audit_logs` table, every auth event recorded — login, MFA, failures |
| **Correlation IDs** | `X-Correlation-Id` header, propagated through Serilog structured logs |
| **Structured Logging** | Serilog with performance threshold warnings (>500ms) and sensitive-term masking |
| **Email (SMTP)** | MailKit — email verification on registration; MailHog for dev |
| **CQRS + MediatR** | `ICommand<T>` / `IQuery<T>` markers, `LoggingBehavior`, `ValidationBehavior` |
| **EF Core + PostgreSQL** | Code-first migrations, `identity` schema, `ApplyConfigurationsFromAssembly` |
| **Health Checks** | `/health` — PostgreSQL + Redis probes |
| **Swagger UI** | Interactive docs with Bearer auth (Development) |
| **Docker** | Multi-stage Alpine build, non-root user; full `docker-compose` with Postgres + Redis + MailHog |
| **GitHub Actions CI/CD** | Build + test on `Pro/**` changes; DockerHub push on `main` |

---

## Tech Stack

- **Runtime** — .NET 8 / ASP.NET Core 8 Minimal APIs
- **Database** — PostgreSQL 16 via `Npgsql.EntityFrameworkCore.PostgreSQL`
- **Cache / Rate Limiting** — Redis 7 via `StackExchange.Redis`
- **CQRS** — `MediatR`
- **Auth** — `Microsoft.AspNetCore.Authentication.JwtBearer`
- **MFA** — `Otp.NET` (TOTP)
- **Email** — `MailKit`
- **Logging** — `Serilog`
- **Docs** — Swashbuckle / Swagger UI
- **Container** — Docker (Alpine runtime, non-root)

---

## Quick Start

### Option A — Docker Compose (recommended)

```bash
git clone https://github.com/mturan07/launcherhero-pro.git
cd launcherhero-pro

docker-compose up --build
```

Services that start:

| Service | URL |
|---|---|
| **API** | `http://localhost:5030` |
| **Swagger UI** | `http://localhost:5030/swagger` |
| **Health Check** | `http://localhost:5030/health` |
| **MailHog** (dev email) | `http://localhost:8025` |

PostgreSQL and Redis start first; the API waits for Postgres to be healthy, then auto-applies EF migrations.

---

### Option B — Local (.NET CLI)

**Prerequisites:** .NET 8 SDK, PostgreSQL 16, Redis.

```bash
# 1. Clone
git clone https://github.com/mturan07/launcherhero-pro.git
cd launcherhero-pro

# 2. Configure connection strings and secrets
#    Edit src/WebAPI/LauncherHero.Pro.WebAPI/appsettings.json

# 3. Run (migrations apply automatically on startup)
dotnet run --project src/WebAPI/LauncherHero.Pro.WebAPI
```

---

## Configuration

All settings live in `appsettings.json`. Values you **must** change before going to production:

```json
{
  "ConnectionStrings": {
    "Identity": "Host=localhost;Port=5432;Database=launcherhero_pro;Username=postgres;Password=postgres;Search Path=identity"
  },
  "Jwt": {
    "SecretKey": "CHANGE_THIS_TO_A_STRONG_SECRET_KEY_MIN_32_CHARS",
    "Issuer": "LauncherHero.Pro",
    "Audience": "LauncherHero.Pro.Clients",
    "AccessTokenExpirationMinutes": 15
  },
  "Redis": {
    "ConnectionString": "localhost:6379"
  },
  "Smtp": {
    "Host": "smtp.example.com",
    "Port": 587,
    "User": "noreply@yourdomain.com",
    "Pass": "CHANGE_THIS_SMTP_PASSWORD",
    "EnableSsl": true,
    "FromDisplayName": "LauncherHero"
  }
}
```

| Key | Description |
|---|---|
| `ConnectionStrings:Identity` | PostgreSQL connection string (schema: `identity`) |
| `Jwt:SecretKey` | Signing key — **min 32 chars**, keep it secret |
| `Jwt:AccessTokenExpirationMinutes` | Access token lifetime (default: 15 min) |
| `Redis:ConnectionString` | Redis connection string |
| `Smtp:Host` / `Smtp:Port` | SMTP server — use MailHog (`localhost:1025`) for local dev |
| `RateLimiting:Login:PermitLimit` | Max login attempts per window (default: 5 per 60s) |

---

## API Reference

All auth endpoints are prefixed with `/api/identity/auth/`.

### Authentication

#### `POST /api/identity/auth/register`
Register and receive a verification email.

```json
// Request
{ "email": "jane@example.com", "password": "MySecret123!" }

// Response 200
{ "message": "Registration successful. Please verify your email." }
```

---

#### `POST /api/identity/auth/verify-email`
Confirm email address with the token from the verification email.

```json
// Request
{ "token": "abc123..." }
```

---

#### `POST /api/identity/auth/login`
Sign in. Returns tokens directly, or an MFA token if MFA is enabled.

```json
// Request
{ "email": "jane@example.com", "password": "MySecret123!" }

// Response 200 — MFA disabled
{
  "accessToken": "eyJhbGci...",
  "refreshToken": "a1b2c3d4...",
  "expiresAt": "2025-01-01T12:15:00Z"
}

// Response 200 — MFA enabled
{
  "requiresMfa": true,
  "mfaToken": "eyJhbGci..."   // short-lived (5 min), use at /verify-mfa
}
```

---

#### `POST /api/identity/auth/verify-mfa`
Complete login when MFA is required.

```json
// Request
{ "mfaToken": "eyJhbGci...", "code": "123456" }

// Response 200 — same shape as full login response
```

---

#### `POST /api/identity/auth/refresh`
Rotate refresh token.

```json
// Request
{ "refreshToken": "a1b2c3d4..." }

// Response 200 — new access + refresh token pair
```

---

#### `POST /api/identity/auth/logout`
Revoke the current session. `[Authorize]`

---

### Multi-Factor Authentication

#### `GET /api/identity/auth/mfa/setup` `[Authorize]`
Generate a TOTP secret and QR code URI.

```json
// Response 200
{
  "secret": "BASE32SECRETHERE",
  "qrCodeUri": "otpauth://totp/LauncherHero.Pro:jane%40example.com?secret=...&issuer=LauncherHero.Pro"
}
```

Scan the `qrCodeUri` with any authenticator app (Google Authenticator, Authy, etc.).

#### `POST /api/identity/auth/mfa/confirm` `[Authorize]`
Verify the first code and enable MFA.

```json
// Request
{ "code": "123456" }
```

---

### Session Management

#### `GET /api/identity/sessions` `[Authorize]`
List all active sessions for the current user.

#### `DELETE /api/identity/sessions/{sessionId}` `[Authorize]`
Revoke a specific session.

#### `DELETE /api/identity/sessions/terminate-all` `[Authorize]`
Revoke all sessions except the current one.

---

### Health Check

#### `GET /health`
Returns the status of all registered health checks.

```json
{
  "status": "Healthy",
  "checks": [
    { "name": "postgres", "status": "Healthy", "duration": 2.1 },
    { "name": "redis",    "status": "Healthy", "duration": 0.4 }
  ]
}
```

---

## Project Structure

```
LauncherHero.Pro/
├── src/
│   ├── WebAPI/
│   │   └── LauncherHero.Pro.WebAPI/
│   │       ├── Endpoints/          # TestEndpoints (protected route examples)
│   │       ├── RateLimiting/       # RedisRateLimiting extension
│   │       ├── Program.cs
│   │       └── appsettings.json
│   │
│   ├── Core/
│   │   ├── LauncherHero.Pro.Shared/
│   │   │   └── Security/           # AppRoles, AppPolicies, JwtOptions
│   │   └── LauncherHero.Pro.Shared.Infrastructure/
│   │       ├── Caching/            # ICacheService, RedisCacheService
│   │       ├── HealthChecks/       # RedisHealthCheck
│   │       ├── Idempotency/        # IdempotencyMiddleware, RedisIdempotencyStore, [Idempotent]
│   │       ├── Logging/            # Serilog setup, ICorrelationIdProvider
│   │       ├── Middleware/         # CorrelationIdMiddleware
│   │       └── DependencyInjection.cs
│   │
│   └── Modules/
│       └── Identity/
│           ├── LauncherHero.Pro.Identity.Domain/
│           │   ├── Entities/       # User, RefreshToken, UserSession, OutboxMessage
│           │   ├── Events/         # UserCreatedDomainEvent
│           │   └── ValueObjects/   # Email, Password
│           │
│           ├── LauncherHero.Pro.Identity.Application/
│           │   ├── Common/
│           │   │   ├── Interfaces/ # IUnitOfWork, IJwtService, IEmailService, ISecurityAuditService, ITotpService
│           │   │   └── Behaviors/  # LoggingBehavior, ValidationBehavior
│           │   └── Features/
│           │       ├── Register/
│           │       ├── Login/
│           │       ├── VerifyEmail/
│           │       ├── RefreshToken/
│           │       ├── Logout/
│           │       └── Mfa/
│           │
│           ├── LauncherHero.Pro.Identity.Infrastructure/
│           │   ├── Persistence/
│           │   │   ├── IdentityDbContext.cs
│           │   │   ├── Configurations/    # EF entity configs
│           │   │   ├── Audit/             # SecurityAuditLog entity
│           │   │   ├── Migrations/
│           │   │   └── Interceptors/      # ConvertDomainEventsToOutboxMessagesInterceptor
│           │   ├── Services/
│           │   │   ├── TokenService.cs    # JWT + Refresh + MFA tokens
│           │   │   ├── TotpService.cs     # TOTP via Otp.NET
│           │   │   ├── EmailService.cs    # MailKit SMTP
│           │   │   ├── SecurityAuditService.cs
│           │   │   └── OutboxProcessor.cs # BackgroundService
│           │   └── Middleware/
│           │       └── SessionValidationMiddleware.cs
│           │
│           └── LauncherHero.Pro.Identity.Api/
│               └── Endpoints/
│                   ├── IdentityEndpoints.cs   # Register, Login, Refresh, Logout, VerifyEmail
│                   ├── MfaEndpoints.cs        # Setup, Confirm, VerifyMfa
│                   └── SessionEndpoints.cs    # List, Revoke, TerminateAll
│
├── docker-compose.yml
├── Dockerfile
└── README.md
```

---

## Enterprise Patterns

### Outbox Pattern
Domain events (e.g., `UserCreatedDomainEvent`) are serialized into the `identity.outbox_messages` table within the same transaction. A `BackgroundService` (`OutboxProcessor`) polls for unprocessed messages and dispatches them — reliable eventual consistency without distributed transactions.

### Idempotency
Decorate any endpoint handler with `[Idempotent]`. The `IdempotencyMiddleware` checks Redis for a prior response using the `Idempotency-Key` request header. Duplicate requests within the TTL window return the cached response immediately.

### Security Audit Log
Every auth event is written to `identity.security_audit_logs` — login success, login failure, MFA required, MFA success/failure. Audit writes are independent of the main UoW transaction; a failed audit write never breaks the auth flow.

### Session Validation
Every authenticated request checks the session cache in Redis. If a session has been revoked (logout, terminate-all), the request is rejected with 401 before reaching any handler.

### Rate Limiting
Redis sliding-window rate limiting per endpoint. Defaults:

| Endpoint | Limit | Window |
|---|---|---|
| `POST /login` | 5 requests | 60 seconds |
| `POST /register` | 3 requests | 300 seconds |
| `POST /refresh` | 10 requests | 60 seconds |
| Global | 100 requests | 1 second |

---

## CI/CD

GitHub Actions workflow at `.github/workflows/pro-ci.yml`:

- **Build & Test** — triggered on push/PR to `main` affecting `Pro/**`
- **Docker Push** — conditional on push to `main`; tags `sha-<7chars>` and `latest`
- Requires `DOCKER_USERNAME` and `DOCKER_PASSWORD` repository secrets

---

## Extending This Template

| What | How |
|---|---|
| **Add a new module** | Mirror the Identity module structure — Domain → Application → Infrastructure → Api |
| **Add a new command** | Create `ICommand<T>` + handler in Application; wire endpoint in Api |
| **Add more audit events** | Add constants to `SecurityEventTypes` and call `ISecurityAuditService.LogAsync` |
| **Add a new domain event** | Implement `IDomainEvent`; the outbox interceptor picks it up automatically |
| **Disable rate limiting** | Remove `UseRateLimiter()` from Program.cs or adjust limits in `appsettings.json` |

---

## LauncherHero Template Family

| Template | Architecture | Best for |
|---|---|---|
| **Starter** | Single project | Learning, prototypes, small APIs |
| **Scale** | Clean Architecture + CQRS | Production monoliths |
| **Pro** *(this)* | Modular + Enterprise patterns | Large teams, complex domains |

---

## License

MIT © [Murat Turan](https://github.com/mturan07)
