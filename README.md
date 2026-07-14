# Personal Finance Tracker

A full-stack personal finance application built with React 19, TypeScript, Tailwind/Shadcn-style source components, TanStack Query, Recharts, ASP.NET Core 8, Identity, JWT, EF Core, and SQL Server.

## Included functionality

- Registration, email verification, login, logout, password reset/change, short-lived JWT access tokens, rotating refresh-token cookies, token-family reuse detection, role authorization, and account lockout.
- Dashboard metrics and charts.
- Income/expense CRUD, server-side search/filter/sort/pagination, CSV export, Excel export, receipt upload, and soft deletion.
- System/custom categories with ownership enforcement.
- Weekly, monthly, and custom budgets with threshold notifications.
- Savings goals with auditable contributions and completion notifications.
- Date-range reports, notification management, profile picture, currency/language/theme preferences, dark mode, and an admin panel.
- SQL Server indexes/constraints, repository/unit of work, validation, Problem Details, rate limiting, secure headers, structured logging, health checks, Swagger, Docker Compose, tests, and CI.

## Repository structure

```text
backend/src/
  PersonalFinanceTracker.Domain
  PersonalFinanceTracker.Application
  PersonalFinanceTracker.Persistence
  PersonalFinanceTracker.Infrastructure
  PersonalFinanceTracker.Api
backend/tests/
frontend/
docs/
scripts/
```

## Fastest start: Docker

Requirements: Docker Desktop or Docker Engine with Compose.

```bash
cp .env.example .env
# Replace every sample value in .env, then run:
docker compose up --build
```

Open:

- Web app: `http://localhost:3000`
- API: `http://localhost:8080`
- Swagger in Development: `http://localhost:8080/swagger`
- Health: `http://localhost:8080/health`

An administrator is seeded only when `SEED_ADMIN_EMAIL` and `SEED_ADMIN_PASSWORD` are set in your local `.env` file. Replace every example value before starting the stack, and never reuse development credentials in a shared or production deployment.

## Run manually

Requirements:

- .NET 8 SDK
- Node.js 22+
- SQL Server 2022 or compatible Azure SQL

Start SQL Server and configure local secrets without committing them:

```bash
dotnet user-secrets --project backend/src/PersonalFinanceTracker.Api set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=PersonalFinanceTracker;User Id=sa;Password=<YOUR_PASSWORD>;TrustServerCertificate=True;Encrypt=False"
dotnet user-secrets --project backend/src/PersonalFinanceTracker.Api set "Jwt:Key" "<AT_LEAST_32_RANDOM_CHARACTERS>"
dotnet user-secrets --project backend/src/PersonalFinanceTracker.Api set "Database:UseEnsureCreated" "true"

dotnet restore PersonalFinanceTracker.sln
dotnet run --project backend/src/PersonalFinanceTracker.Api
```

In a second terminal:

```bash
cd frontend
cp .env.example .env
npm install
npm run dev
```

The manual API defaults to `http://localhost:5080`; the frontend sample environment points there.

## Database workflows

Local Docker uses `Database:UseEnsureCreated=true` for immediate startup. For reviewed, production-style migrations:

```bash
export PFT_DESIGN_TIME_CONNECTION="Server=localhost,1433;Database=PersonalFinanceTracker;User Id=sa;Password=<YOUR_PASSWORD>;TrustServerCertificate=True;Encrypt=False"
cd backend
dotnet tool restore
cd ..
./scripts/create-migration.sh InitialCreate
./scripts/update-database.sh
```

Set `Database__UseEnsureCreated=false` after migrations exist. Commit migration source files after reviewing generated SQL.

## Email verification in development

When no SMTP host is configured, verification and password-reset emails are written to API logs. Configure `Email:*` settings for real delivery.

## Tests and quality checks

```bash
dotnet test PersonalFinanceTracker.sln
cd frontend
npm run typecheck
npm run test
npm run build
```

## Security notes

- Do not commit production secrets.
- Serve frontend and API only over HTTPS.
- Keep CORS origins exact.
- Store access tokens in memory; refresh tokens are HttpOnly cookies and hashed in the database.
- Receipt files are stored outside the public web root and are served only through ownership-protected API endpoints. The local file store is suitable for one-instance deployments; replace it with authenticated object storage and malware scanning for larger production deployments.
- The starter uses one preferred currency per account and does not perform foreign-exchange conversion. A preference change is blocked after financial records exist to prevent misleading totals.
- Apply Content Security Policy to the frontend host. The API returns a restrictive API-specific CSP.
- Review retention, privacy, backup, audit, tax, and financial regulations for the deployment jurisdiction.

See [Architecture](docs/ARCHITECTURE.md), [ERD](docs/ERD.md), [API](docs/API.md), [Deployment](docs/DEPLOYMENT.md), and [Build Verification](BUILD_VERIFICATION.md).

## Suggested Git history

```text
chore(repo): initialize full-stack finance tracker
feat(auth): add Identity JWT and rotating refresh tokens
feat(finance): add categories transactions and exports
feat(planning): add budgets alerts and savings goals
feat(analytics): add dashboard reports and notifications
feat(web): add responsive React dashboard and account flows
test: add domain application and frontend tests
chore(devops): add Docker CI and deployment documentation
```
