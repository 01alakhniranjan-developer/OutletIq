# OutletIQ Study Guide

This guide walks through OutletIQ the way you would explain it in an interview: first the problem, then the design, then each feature with the exact files to read. Read it next to the code. Every section ends with "Read these files" and a few questions to check yourself.

Suggested order: sections 1 to 4 on day one (big picture and request flow), then one feature per sitting.

---

## 1. The business problem

A chain of tea and snack outlets (think railway stations, offices, airports) has 20+ counters and one head office.

- **Counters lose internet** several times a day. Billing must never stop.
- **Head office needs one truth**: every bill exactly once. A duplicate inflates sales; a lost bill loses money and stock accuracy.
- **Cash goes missing** sometimes. At day end the manager counts the drawer and the system must say whether it matches cash sales.
- **Stock** must go down with every sale, and someone must know when an item is about to run out.
- **Managers ask questions** ("which outlet sold most this week?") and should not have to wait for a developer to write a report.

Every design decision below traces back to one of these five lines. When an interviewer asks "why did you do X?", answer with the business reason first.

## 2. The big picture

```
Browser (Angular)                       Server (ASP.NET Core)                      Data
─────────────────                       ─────────────────────                      ────
POS page ─ save bill ─► local outbox
             (localStorage)
SyncService ─ every 30 s / online ─► POST /api/sync/bills ─► BillSyncService ─► bills, bill_lines,
                                                                               stock_movements, stocks
Dashboard ─ forkJoin(4 calls) ─────► /api/reports/* ─► ReportService ─► Redis ─► (miss) Dapper SQL
AI page ─ question ────────────────► /api/ai/ask ─► AiAssistantService ─► model ─► SqlGuard
                                                       ─► AiQueryExecutor (read-only role) ─► ai_* views
```

**Two rules make the system safe:**

1. **The client creates the bill's identity** (a GUID) at sale time. That id is the idempotency key for every retry.
2. **The database is the last line of defence**: primary key, unique indexes, atomic SQL updates and roles. The C# checks make the happy path fast and friendly; the database guarantees correctness even when two requests race.

## 3. Backend layers (Clean Architecture)

| Project | What lives there | Depends on |
|---------|------------------|-----------|
| `OutletIQ.Domain` | Entities with behaviour: `Bill.Create`, `Bill.Void`, `DayClose.Create`, GST slabs, money rounding | nothing |
| `OutletIQ.Application` | One folder per feature (`Features/Bills`, `Features/Stock` ...): DTOs, validators, service interface + implementation. Cross-cutting pieces in `Common` | Domain, EF Core abstractions |
| `OutletIQ.Infrastructure` | `AppDbContext`, entity configurations, migrations, `StockLedger` (raw SQL), `ReportQueries` (Dapper), Redis setup, JWT, password hashing, AI providers, seed data | Application |
| `OutletIQ.Api` | Controllers, `Program.cs`, exception handler, validation filter, correlation id, policies | Infrastructure |

**Why the dependency arrows point inward:** the business rules (Domain) can be tested with plain `new Bill(...)` and no database. Infrastructure can be swapped (a different AI provider, a different cache) without touching use cases.

**A pragmatic choice you should be able to defend:** the Application layer uses `IAppDbContext` with `DbSet<T>` directly instead of a repository per entity. EF Core already is a unit of work and a set of repositories; another layer on top would mostly forward calls. The trade-off: Application references EF Core abstractions. Reporting SQL, stock upserts and AI execution are behind interfaces (`IReportQueries`, `IStockLedger`, `IAiQueryExecutor`) because those are database-specific.

**Read these files:**
- `src/backend/OutletIQ.Application/DependencyInjection.cs`
- `src/backend/OutletIQ.Infrastructure/DependencyInjection.cs`
- `src/backend/OutletIQ.Api/Program.cs`

**Check yourself:** Why are services registered as *scoped*? (Answer: they use the DbContext, which is scoped to one HTTP request.) What would break if `IOutletScope` were a singleton? (It caches the current user's outlets, so users would see each other's outlets.)

## 4. Life of a request

Take `POST /api/bills/{id}/void` by an outlet manager:

1. **`CorrelationIdMiddleware`** gives the request an id, adds it to the response header and every log line.
2. **`UseExceptionHandler`** wraps everything after it, so any exception becomes ProblemDetails.
3. **Authentication** validates the JWT (issuer, audience, signature, expiry) and builds `HttpContext.User` from its claims (`sub`, `role`, `outlet`...).
4. **Authorization**: `[Authorize(Policy = Policies.ManagerOrAbove)]` checks the role. A cashier gets 403 here, before any of our code runs.
5. **Model binding** turns the JSON body into `VoidBillRequest`.
6. **`ValidationFilter`** finds `IValidator<VoidBillRequest>` and runs it. Invalid → `ValidationException` → 400 with field errors.
7. **Controller** calls `IBillService.VoidAsync`. Controllers have no logic: one line each.
8. **`BillService`** loads the bill, checks the outlet is in the user's scope (`IOutletScope`), checks the day is not closed, calls the domain method `bill.Void(...)`, adds reversal stock movements and an audit row, saves, applies the stock change, commits.
9. Any `DomainException` (already voided) or `ConflictException` (day closed) is turned into 409 by `GlobalExceptionHandler`.

**Read these files:** `Api/Common/*.cs`, `Api/Controllers/BillsController.cs`, `Application/Features/Bills/BillService.cs`.

**Check yourself:** Where is the role check and where is the outlet check, and why are they in different layers? (Role = "what kind of action", fits the HTTP endpoint. Outlet = "which rows", needs data, lives in the application layer and is reused by every service.)

## 5. Domain model

| Entity | Key rules |
|--------|-----------|
| `Outlet` | Code (e.g. `PAT01`) is upper-case and unique; prefixes bill numbers |
| `Item` | SKU unique; GST must be an allowed slab (0, 5, 18, 40 since 22 Sep 2025) |
| `OutletItemPrice` | Price per outlet per item, excluding GST. Same samosa can cost more in Delhi |
| `Stock` | One row per outlet + item. Quantity may go **negative** (an offline sale already happened physically) |
| `StockMovement` | Append-only ledger: StockIn, Sale, SaleReversal, Adjustment |
| `Bill` / `BillLine` | Aggregate root. Totals are always calculated in `Bill.Create`. Void never deletes |
| `DayClose` | One per outlet per business date. Status from counted vs expected cash with a tolerance |
| `User` / `UserOutlet` | Role + assigned outlets. Admin has no assignment and sees everything |
| `AuditLog` | Who did what to which record, with JSON details |
| `AiQueryLog` | Every AI question, SQL, success, row count, time taken |

**Money:** `Money.Round` rounds half away from zero to 2 decimals. GST is rounded per line, then summed. Decimal, never double, for money.

**Encapsulation:** setters are private; state changes go through methods (`Void`, `SetPrice`, `Update`). Collections are exposed as `IReadOnlyCollection` over a private `List` (EF Core is told to use the backing field).

**Read these files:** `src/backend/OutletIQ.Domain/Entities/Bill.cs`, `DayClose.cs`, `Common/Money.cs`, `Common/GstRates.cs`, and `tests/OutletIQ.UnitTests/Domain/*`.

## 6. Feature: offline-first sync (the heart of the project)

### On the device (Angular)
- `features/pos/checkout.service.ts` builds the bill: `crypto.randomUUID()` for the id, a bill number from `core/offline/bill-number.service.ts` (`OUTLET-yyMMdd-DEVICE-seq`), business date, prices and GST from the cached catalog.
- `core/offline/offline-queue.service.ts` keeps the outbox in localStorage (survives reloads and logout).
- `core/offline/sync.service.ts` sends up to 200 pending bills on app start, every 30 seconds, when the browser fires `online`, and on "Sync now". `exhaustMap` makes sure two syncs never overlap. Created/Duplicate → removed from the outbox. Rejected → kept and shown. Network error → nothing changes, retry later.
- `features/pos/catalog-cache.service.ts` caches the catalog per outlet so the POS opens without internet.

### On the server
`Application/Features/Bills/BillSyncService.cs`, per bill:
1. Does `bills.id` already exist? → **Duplicate** (checked first, so a retry is always fine).
2. Outlet in the user's scope? Items known? Bill number free for this outlet? Otherwise **Rejected** with a message.
3. `Bill.Create` recalculates every total from the lines (the client's totals are never trusted).
4. Is the business day already closed? → still saved, marked `IsLateEntry`.
5. Own transaction: insert bill + lines + sale movements, then `StockLedger` subtracts stock with one SQL upsert per item, commit.
6. If two identical requests race, the second insert hits the primary key, EF throws `DbUpdateException`, we re-check and answer **Duplicate**.

**Why per-bill transactions?** A batch of 50 bills with one bad line should save 49, not 0. The device then only keeps the bad one.

**Why not trust the client's totals?** The client is outside our control (old app version, tampering). We do trust the client's *unit price and GST* at sale time, because that is what the customer actually paid when the device was offline with a cached price list. The server validates the GST slab and that the item exists.

**Read these files:** the files above plus `Infrastructure/Persistence/StockLedger.cs`, `tests/OutletIQ.IntegrationTests/SyncTests.cs` (look at the parallel-uploads test).

**Check yourself:**
- The response to a successful sync is lost. What happens next? (Device resends, server says Duplicate, device removes it.)
- Two devices at one outlet both produce bill number `...-0007`. Why can't that happen? (The device code is part of the number.)
- Why can stock go negative?

## 7. Feature: stock

- Every sale writes a `StockMovement` row and changes `stocks.quantity` with:
  ```sql
  INSERT INTO stocks (outlet_id, item_id, quantity, reorder_level) VALUES (...)
  ON CONFLICT (outlet_id, item_id) DO UPDATE SET quantity = stocks.quantity + EXCLUDED.quantity
  ```
  The database does "read, add, write" in one statement while holding the row lock, so two cashiers selling the last samosa at the same moment cannot overwrite each other (the classic **lost update** problem).
- Changes are applied in a stable order (by outlet, then item) so two transactions never lock the same rows in opposite order (deadlock prevention).
- Low stock = `quantity <= reorder_level`, returned by `GET /api/stock/low` for all outlets in scope.

**Read:** `Application/Features/Stock/StockService.cs`, `Infrastructure/Persistence/StockLedger.cs`.

## 8. Feature: void and audit

`BillService.VoidAsync` + `Bill.Void`. Rules: manager or above, bill in scope, day not closed, not already voided, reason required. In **one transaction**: status change, reversal movements, audit row, stock back. `AuditWriter` adds the audit row to the same DbContext, so it is saved by the same `SaveChanges`: an action without its audit entry is impossible.

Bills of other outlets return **404, not 403**, so a user cannot even learn that a bill id exists.

## 9. Feature: day close

`Application/Features/DayClose/DayCloseService.cs`:
- **Preview** groups the day's bills by status and payment mode in one query. Expected cash = completed cash bills (voided bills are excluded, because that cash was handed back).
- **Close** creates `DayClose` with `Difference = counted - expected` and `Balanced` if within the tolerance (₹1 by default, from configuration).
- Future dates are refused. A second close for the same day is refused twice over: a check in C#, and the unique index `(outlet_id, business_date)` for the race case.
- After closing: bills of that day cannot be voided; late offline bills are still accepted and flagged.

**Business date vs server time:** `IBusinessClock` converts UTC to Asia/Kolkata. Between 00:00 and 05:30 IST, UTC is still "yesterday", so using `DateTime.UtcNow.Date` would put early sales on the wrong day. See `Application/Common/BusinessClock.cs` and its unit test.

## 10. Feature: head-office reports and Redis

- `ReportService` (Application) decides *what* and caches; `ReportQueries` (Infrastructure) runs Dapper SQL.
- **Why Dapper here?** Reports are aggregations (`SUM`, `GROUP BY`) over many rows. Hand-written SQL is clearer and faster than loading entities. EF Core stays for writes, where change tracking and transactions shine. This is a small **CQRS** split: different models for reads and writes.
- **Cache-aside** (`Common/Caching/DistributedCacheExtensions.cs`): read cache → on miss query DB → store JSON with a TTL. Redis errors are swallowed, so if Redis is down, reports still work (slower). The health check reports *Degraded*, not *Unhealthy*.
- **Cache key** = report name + parameters + a SHA-256 hash of the user's sorted outlet ids. Two users with different outlets never share an entry.
- **TTL** = 60 s when the range includes today (still changing), 10 min for past ranges.
- **Weekly comparison** builds both weeks from one query of 14 daily totals. The pure function `BuildWeeklyComparison` is unit tested.

**Check yourself:** Why not delete cache entries when a bill is synced? (Possible, but you must find every key that includes that outlet and date range: many combinations. A short TTL is simpler and accurate enough for a dashboard. Mention this trade-off.)

## 11. Feature: AI assistant (natural language to SQL)

Flow in `Application/Features/Ai/AiAssistantService.cs`:

1. **Generate**: `IAiSqlProvider.GenerateSqlAsync` gets the question, today's business date and the schema of the `ai_*` views (`AiSchema.cs`). The model never sees base tables or data at this step.
2. **Guard**: `SqlGuard.Validate` allows exactly one `SELECT`/`WITH`, no comments, no semicolons, no dollar quoting, no `INTO`, no locking clauses, no write keywords, no `pg_*` functions, no `set_config` (even written as a quoted identifier).
3. **Execute** (`Infrastructure/Ai/AiQueryExecutor.cs`) in a transaction that is:
   - `READ ONLY` (PostgreSQL itself refuses writes),
   - limited by `statement_timeout`,
   - running as `outletiq_ai_reader` (`SET LOCAL ROLE`), a role with SELECT on the six views only,
   - scoped with `set_config('app.allowed_outlets', '<ids>', true)`, which the views use in their `WHERE`,
   - wrapped in `SELECT * FROM (...) LIMIT 200`,
   - always rolled back.
4. **Summarise**: the provider turns at most 30 rows into 1 to 3 sentences.
5. **Chart**: `ChartSuggester` picks a label column and the most "money-like" numeric column: dates → line chart, else bar.
6. **Log**: every question goes to `ai_query_logs`.

This is **defence in depth**: the guard could have a bug, so the database role, the read-only transaction and the row-filtering views each stop the attack on their own. The integration tests prove it by running malicious SQL straight into the executor (`SecurityTests.cs`).

**Providers** (`Infrastructure/Ai`): `FakeAiSqlProvider` matches keywords to prepared SQL, so the feature works offline and in tests. `AnthropicSqlProvider` calls Claude through the official SDK with server-side refusal fallbacks. Which one runs is configuration only (`Ai:Provider`). The API refuses to start with `Anthropic` and no key (fail fast).

**The migration that creates the security layer:** `Infrastructure/Persistence/Migrations/*_AddAiReadOnlyViews.cs`.

## 12. Security summary

| Concern | How |
|---------|-----|
| Authentication | JWT (HMAC-SHA256), 8-hour expiry, issuer/audience/lifetime validated, key from configuration (≥32 chars, startup fails otherwise) |
| Passwords | ASP.NET Core Identity `PasswordHasher` (PBKDF2, salted, 100k iterations); same error for unknown user and wrong password |
| Authorization | Fallback policy = every endpoint needs a user; named policies for roles; outlet scope in `IOutletScope` |
| Data leaks | Other outlets' bills → 404; report cache keys include scope; AI views filter by scope |
| Abuse | Rate limits: AI 10/min per user, login 20/min per IP (`ASPNETCORE_FORWARDEDHEADERS_ENABLED` so the real client IP is used behind nginx) |
| Errors | ProblemDetails, no stack traces to clients, correlation id in logs |
| Secrets | Nothing in git: `.env` ignored, keys via environment variables, dev key only in `appsettings.Development.json` |
| Audit | Price changes, voids, stock-in, day close, users, items, outlets |

**Known limitations** (say them before the interviewer finds them): no refresh tokens, outlet claims are refreshed only at next login, the audit log is head-office wide for area managers.

## 13. Database design (PostgreSQL)

- **snake_case** names through `EFCore.NamingConventions`, enums stored as text (`'Cash'`, `'Voided'`) so SQL and the AI read naturally and reordering an enum never corrupts data.
- **Keys:** GUIDs everywhere (client-generated for bills), composite keys for `stocks`, `outlet_item_prices`, `user_outlets`.
- **Indexes:** unique `(outlet_id, bill_number)`, unique `(outlet_id, business_date)` on day closes, `(outlet_id, business_date)` on bills for reports, `(outlet_id, created_at)` on stock movements.
- **Types:** `numeric(18,2)` money, `numeric(14,3)` quantities, `date` business dates, `timestamptz` instants (always UTC: a value converter turns `+05:30` into UTC because Npgsql refuses non-UTC offsets), `jsonb` audit details.
- **Migrations:** EF Core generated `InitialCreate`, plus a hand-written migration for views, function, role and grants. CI fails if the model changes without a migration (`dotnet ef migrations has-pending-model-changes`).

Try it: `docker compose exec postgres psql -U outletiq -d outletiq` then `\dt`, `\dv`, `\d bills`.

## 14. Frontend (Angular 22)

| Topic | Where |
|-------|-------|
| Standalone + zoneless app config | `src/app/app.config.ts`, `app.routes.ts` |
| Lazy routes, guards (`authGuard`, `guestGuard`, `roleGuard`) | `app.routes.ts`, `core/auth/*.guard.ts` |
| JWT interceptor (adds token, logs out on 401) | `core/auth/auth.interceptor.ts` |
| Error interceptor (ProblemDetails → toast, can be skipped per request with an `HttpContext` token) | `core/http/error.interceptor.ts` |
| State with signals (`signal`, `computed`, `linkedSignal`) | `core/auth/auth.service.ts`, `core/outlet/outlet-context.service.ts`, `features/pos/cart.store.ts` |
| Pure, testable cart maths | `features/pos/cart-math.ts` |
| Offline outbox and sync | `core/offline/*` |
| Parallel API calls with `forkJoin` | `features/dashboard/` |
| Reusable chart with signal inputs + `afterRenderEffect` | `shared/chart/chart.ts` |
| Typed reactive forms, `FormArray` | `features/stock/` (stock-in form) |

**Signals vs RxJS in this app:** signals hold *state* the template reads (current user, cart, pending count). RxJS handles *events over time* (HTTP, the 30-second timer, the `online` event) and their coordination (`exhaustMap`, `forkJoin`). Bridge with `toSignal` or by setting a signal inside `tap`.

## 15. Testing strategy

| Level | Tool | What it proves | Count |
|-------|------|----------------|-------|
| Unit (backend) | xUnit | Domain rules, rounding, SQL guard, validators, chart choice, cache keys, business date | 82 |
| Integration | xUnit + `WebApplicationFactory` + Testcontainers PostgreSQL | Real HTTP pipeline + real SQL: idempotency under concurrency, scoping, void, day close, AI role security | 17 |
| Unit (frontend) | Vitest + TestBed + `HttpTestingController` | Cart maths, bill numbers, outbox, sync results, auth, guards, interceptor, pages | 76 |
| End-to-end | `scripts/smoke-test.sh` | The running stack through nginx: 20 checks | 20 |

Why Testcontainers instead of the EF in-memory provider: the in-memory provider has no unique indexes, no transactions, no raw SQL and no roles, so the most important behaviours could not be tested with it.

## 16. DevOps

- **Dockerfiles:** multi-stage. Restore is a separate layer (copy `.csproj` files first) so code changes don't re-download packages. Runtime image runs as non-root. nginx config is a template, so the API address can change per environment without rebuilding.
- **docker-compose:** PostgreSQL and Redis with health checks; the API waits for `service_healthy`. Required variables fail fast with a clear message (`${JWT_KEY:?...}`).
- **CI (`.github/workflows/ci.yml`):** backend build + unit + integration tests + migration check; frontend tests + production build; then builds both images, starts the whole stack and runs the smoke test through nginx.
- **CD (`deploy-azure.yml`):** manual only. OIDC login to Azure (no stored cloud password), push images to Azure Container Registry, update Azure Container Apps. See `docs/azure-deployment.md`.

## 17. Exercises (do these to really own the project)

1. Add a `GET /api/reports/hourly-sales` endpoint (peak hours per outlet). Dapper query, cache it, add a unit test for any pure logic and a chart on the dashboard.
2. Implement **partial returns**: return 1 of 3 samosas. Design the entity (a `BillReturn` with lines?), the stock movement, the audit entry and the effect on day close.
3. Add **refresh tokens**: a `refresh_tokens` table, rotation on use, revoke on logout. Update the Angular interceptor to refresh on 401 once.
4. Make the low-stock alert **push-based**: when stock crosses the reorder level, write an outbox row in the same transaction and have a background service (`BackgroundService`) send it.
5. Move the outbox from localStorage to **IndexedDB** and explain why (size limits, async API).
6. Write a test that two managers closing the same day at the same moment get one `201` and one `409`.
7. Add an index you think a report needs, prove it with `EXPLAIN ANALYZE` before and after.

## 18. How to talk about this project (2-minute version)

> "OutletIQ is a multi-outlet POS platform I built with .NET 10, Angular 22 and PostgreSQL. The hard problem was offline billing: counters lose internet, but head office must get every bill exactly once. I made the device generate the bill's GUID and treated it as an idempotency key: the sync endpoint answers Created, Duplicate or Rejected per bill, each bill in its own transaction, and the primary key handles the race when two retries arrive together; I have an integration test that fires six parallel uploads and asserts one Created. Stock is updated with an atomic upsert to avoid lost updates. Reports use Dapper with Redis cache-aside, keyed by the user's outlet scope. The AI assistant converts questions to SQL, but the SQL runs read-only, with a timeout, as a database role that can only read views pre-filtered to the user's outlets, so even a bad query can't leak or change data. Everything runs in Docker Compose, and GitHub Actions runs unit tests, Testcontainers integration tests and an end-to-end smoke test on every push."
