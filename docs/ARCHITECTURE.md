# Architecture

The repository uses a pragmatic Clean Architecture split:

- **Domain** contains financial entities, enums, and deterministic financial calculations. It has no infrastructure dependencies.
- **Application** contains use-case services, DTOs, validation, abstractions, and a MediatR validation pipeline.
- **Persistence** contains EF Core, ASP.NET Core Identity storage, SQL Server mappings, repositories, unit of work, seeding, and database initialization.
- **Infrastructure** contains JWT creation, email delivery, and file storage.
- **API** contains HTTP concerns: authentication endpoints, authorization, controllers, request limits, rate limiting, middleware, health checks, and Swagger.
- **Frontend** uses feature pages, reusable UI components, TanStack Query for server state, React Context for auth/theme, and an Axios refresh interceptor.

```mermaid
flowchart LR
  Browser[React 19 Web App] -->|HTTPS + JWT| API[ASP.NET Core API]
  API --> Application[Application Services]
  Application --> Domain[Domain Model]
  Application --> Repositories[Repository + Unit of Work]
  Repositories --> EF[EF Core / Identity]
  EF --> SQL[(SQL Server)]
  API --> Files[Validated File Storage]
  API --> Email[SMTP / Development Logger]
```

## Authentication

Access tokens are short lived and held in application memory. Refresh tokens are random 64-byte values stored in an HttpOnly cookie; only a SHA-256 hash is stored in SQL Server. Refresh tokens rotate on every use. Reuse of a revoked token revokes the active token family.

The refresh cookie uses `SameSite=Lax`, a narrow path, and `Secure` outside development. Production deployments must use HTTPS, a strict CORS allowlist, and same-site frontend/API hosting where possible.

## Financial data

All persisted money uses `decimal(18,2)`. Timestamps are stored in UTC. Transactions are soft-deleted. Budget usage and savings totals are derived from transaction/contribution records instead of trusting mutable aggregate fields.
