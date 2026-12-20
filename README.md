# OutletIQ

**A multi-outlet retail and POS sales platform with offline-first billing, head-office reporting and an AI assistant.**

OutletIQ is built for a retail chain that runs many outlets from one head office (the demo data is a chain of tea and snack counters across Bihar, Jharkhand, Bengal and North India). Every outlet keeps billing when the internet drops, and its bills sync to the head office later with **no duplicate and no lost bill**. The head office gets stock, day-close and sales reports, plus an assistant that answers questions like *"Which outlets sold the most this week?"* in plain language with a chart.

![.NET 10](https://img.shields.io/badge/.NET-10%20LTS-512BD4) ![Angular 22](https://img.shields.io/badge/Angular-22-DD0031) ![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-4169E1) ![Redis](https://img.shields.io/badge/Redis-7-DC382D) ![Docker](https://img.shields.io/badge/Docker-Compose-2496ED)

---

## What it does

| Area | Highlights |
|------|-----------|
| **POS billing** | Unique bill number per outlet and device (`PAT01-261220-DA3F2-0007`), Cash / UPI / Card, GST calculated per line (current slabs 0, 5, 18, 40%) |
| **Offline-first sync** | Bills are saved in the browser first, then pushed to the server. The device generates the bill id, so retries are idempotent: the server answers `Created`, `Duplicate` or `Rejected` per bill |
| **Inventory** | Stock goes down on every sale with an atomic SQL upsert (no lost updates), stock-in, reorder levels, low-stock alerts, full movement ledger |
| **Void / return** | A bill is never deleted: it is marked `Voided` with who, when and why, stock goes back, and an audit entry is written in the same transaction |
| **Day close** | Expected cash vs counted cash per outlet per day, `Balanced` or `Mismatch`, one close per day enforced by the database, late offline bills flagged |
| **Head-office reports** | Sales summary, payment-mode split, top outlets, top items, this week vs last week. Dapper SQL, cached in Redis per user scope |
| **Security** | JWT, four roles (Cashier, Outlet Manager, Area Manager, Admin), outlet-level data scoping, rate limiting, audit trail |
| **AI assistant** | Natural language → SQL → answer + chart. The SQL is validated, then run read-only, with a timeout, under a database role that can only read views already filtered to the user's outlets |

## Architecture

Clean Architecture on the backend: the business rules do not depend on ASP.NET, EF Core or PostgreSQL.

```
                 ┌───────────────────────────┐
                 │ Angular 22 (signals, RxJS) │  offline outbox in localStorage
                 └────────────┬──────────────┘
                              │ /api  (nginx reverse proxy)
                 ┌────────────▼─────────────┐
                 │  OutletIQ.Api            │  controllers, JWT, policies, rate limits,
                 │                          │  ProblemDetails, validation filter
                 ├──────────────────────────┤
                 │  OutletIQ.Application    │  use cases (services), DTOs, FluentValidation,
                 │                          │  outlet scope, SQL guard, cache-aside
                 ├──────────────────────────┤
                 │  OutletIQ.Domain         │  entities + rules: Bill, DayClose, Stock, GST
                 ├──────────────────────────┤
                 │  OutletIQ.Infrastructure │  EF Core (writes), Dapper (reports), Redis,
                 │                          │  JWT, AI providers, migrations, seed data
                 └──────┬───────────┬───────┘
                        │           │
               ┌────────▼───┐  ┌────▼─────┐
               │ PostgreSQL │  │  Redis   │
               └────────────┘  └──────────┘
```

## Tech stack

| Area | Technology |
|------|------------|
| Backend | ASP.NET Core Web API on **.NET 10 (LTS)**, controllers, Clean Architecture |
| Data | **EF Core 10** + Npgsql for writes and migrations, **Dapper** for report queries |
| Database | **PostgreSQL 17** (snake_case schema, unique indexes, views, roles) |
| Cache | **Redis 7** through `IDistributedCache` (falls back to in-memory) |
| Validation | FluentValidation, RFC 7807 ProblemDetails errors |
| Auth | JWT bearer, role policies, outlet-level scoping |
| AI | Pluggable `IAiSqlProvider`: a deterministic **Fake** provider (default, offline) or **Claude** via the official Anthropic .NET SDK |
| Frontend | **Angular 22**: standalone components, zoneless, signals, RxJS, typed reactive forms, Chart.js |
| Tests | xUnit (82 unit + 17 integration with **Testcontainers** PostgreSQL), Vitest (76 Angular tests), an end-to-end smoke script |
| DevOps | Docker multi-stage builds, Docker Compose, GitHub Actions CI, Azure Container Apps deployment workflow (manual) |

## Quick start (Docker, recommended)

You need Docker Desktop (or Docker Engine with Compose).

```bash
cp .env.example .env          # local placeholders; change JWT_KEY for anything shared
docker compose up --build
```

- Web app: <http://localhost:8080>
- API health: <http://localhost:8080/health> (also directly on <http://localhost:5080/health>)
- PostgreSQL: `localhost:5433` (user `outletiq`, password from `.env`)

The first start applies migrations and loads demo data: 8 outlets, 15 items, about two weeks of sales and day closes.

| Demo user | Password | Role | Sees |
|-----------|----------|------|------|
| `admin` | `Admin@123` | Admin | all outlets, master data, users |
| `area.manager` | `Area@123` | Area Manager | 4 outlets in Bihar and Jharkhand |
| `manager.pat01` | `Manager@123` | Outlet Manager | PAT01 |
| `cashier.pat01` | `Cashier@123` | Cashier | PAT01 (POS) |

These passwords exist only in the demo seed data. Set `SEED_DEMO_DATA=false` for a clean database.

## Run without Docker (for development)

Requirements: .NET SDK 10, Node 22+, and PostgreSQL. Redis is optional: without it the API uses an in-memory cache.

```bash
# 1. PostgreSQL (and optionally Redis) in Docker
docker run -d --name outletiq-pg -p 5432:5432 \
  -e POSTGRES_DB=outletiq -e POSTGRES_USER=outletiq -e POSTGRES_PASSWORD=outletiq_dev postgres:17-alpine
docker run -d --name outletiq-redis -p 6379:6379 redis:7-alpine

# 2. API on http://localhost:5080 (interactive API docs at http://localhost:5080/scalar)
dotnet run --project src/backend/OutletIQ.Api --launch-profile http

# 3. Angular on http://localhost:4200 (proxies /api to :5080)
cd src/frontend/outletiq-web
npm ci
npm start
```

`appsettings.Development.json` already points at these containers and contains a development-only JWT key.

## Tests

```bash
dotnet test tests/OutletIQ.UnitTests            # domain rules, SQL guard, validators, reports
dotnet test tests/OutletIQ.IntegrationTests     # real PostgreSQL in Docker via Testcontainers
cd src/frontend/outletiq-web && npm run test:ci # Angular (Vitest)
./scripts/smoke-test.sh http://localhost:8080   # 20 end-to-end checks against a running stack (needs curl, jq, bc)
```

The integration tests cover the hard parts against a real database: six parallel uploads of the same bill save it exactly once, a bad bill in a batch does not block the good ones, voids restore stock, day close rejects a second close and flags late bills, and AI SQL cannot read base tables, cannot write, and only sees the outlets in scope.

## Using a real AI model

The default `Fake` provider recognises common questions and needs no key. To use Claude:

```bash
# .env
AI_PROVIDER=Anthropic
AI_API_KEY=<your Anthropic API key>   # never commit it; .env is git-ignored
AI_MODEL=claude-opus-5-5
```

Only the schema of the `ai_*` views and at most 30 result rows are sent to the model. Questions, generated SQL and outcomes are logged in `ai_query_logs`.

## Project structure

```
OutletIQ/
├── src/
│   ├── backend/
│   │   ├── OutletIQ.Domain/          # entities and business rules, no dependencies
│   │   ├── OutletIQ.Application/     # use cases by feature: Bills, Stock, DayClose, Reports, Ai, ...
│   │   ├── OutletIQ.Infrastructure/  # EF Core, migrations, Dapper, Redis, JWT, AI providers, seed
│   │   ├── OutletIQ.Api/             # controllers, Program.cs, middleware
│   │   └── Dockerfile
│   └── frontend/
│       └── outletiq-web/             # Angular app + Dockerfile + nginx.conf
├── tests/
│   ├── OutletIQ.UnitTests/
│   └── OutletIQ.IntegrationTests/
├── docs/
│   ├── STUDY_GUIDE.md                # how the project works, file by file
│   ├── INTERVIEW_QUESTIONS.md        # questions this project can lead to, with answers
│   ├── api-contract.md               # every endpoint and JSON shape
│   └── azure-deployment.md           # how to deploy to Azure Container Apps
├── scripts/smoke-test.sh
├── .github/workflows/                # ci.yml (automatic), deploy-azure.yml (manual only)
├── docker-compose.yml
├── Directory.Packages.props          # central NuGet versions
└── OutletIQ.sln
```

## Documentation

- **[Study guide](docs/STUDY_GUIDE.md)**: architecture, request flow, every feature explained with the files to read, and exercises.
- **[Interview questions](docs/INTERVIEW_QUESTIONS.md)**: questions an interviewer can ask about this project and its stack, with model answers.
- **[API contract](docs/api-contract.md)**: endpoints, roles and JSON shapes.
- **[Azure deployment](docs/azure-deployment.md)**: the prepared (not active) Azure Container Apps setup.

## Roadmap

Good next steps:

- Refresh tokens and token revocation (today a token lives for one shift, 8 hours)
- Partial returns (today a return cancels the whole bill)
- IndexedDB instead of localStorage for very large offline queues
- Outlet-level filtering of the audit log for area managers (today it is head-office wide)
- OpenTelemetry tracing, and an outbox + message queue to push stock alerts to managers

## Author

**Alakh Niranjan**
Full-stack developer (.NET, Angular, PostgreSQL)
GitHub: [@01alakhniranjan-developer](https://github.com/01alakhniranjan-developer)
