# OutletIQ Interview Questions

Questions an interviewer can ask once they see OutletIQ on your resume, grouped by topic, with model answers. Answer in your own words; the point is to understand *why*, not to memorise. Where the project has the answer in code, the file is named so you can show it.

**How to use this:** cover the answer, say yours out loud, then compare. Mark the ones you stumble on and re-read that part of the [study guide](STUDY_GUIDE.md).

---

## A. About the project (always asked first)

**1. Tell me about this project.**
Use the 2-minute version at the end of the study guide: the business problem (outlets lose internet, head office needs every bill exactly once), then the three strongest technical points (idempotent sync, atomic stock, secure AI SQL), then the stack and testing.

**2. What was the hardest problem?**
Offline sync without duplicates or losses. A device may send a bill, the server saves it, and the response is lost. If the device retries, a naive server inserts a second bill. I solved it with a client-generated GUID as an idempotency key, a per-bill result (Created / Duplicate / Rejected), per-bill transactions, and the primary key as the final guard for concurrent retries (`BillSyncService.cs`, `SyncTests.cs`).

**3. Why did you choose this architecture?**
Clean Architecture keeps business rules (bill totals, void rules, day close) free of frameworks, so they are unit tested without a database, and infrastructure (AI provider, cache) can change without touching use cases. It is a modular monolith: one deployable, clear internal boundaries. Microservices would add network calls, distributed transactions and deployment cost with no benefit at this size.

**4. What would you change if you had more time?**
Refresh tokens, partial returns, IndexedDB for the offline queue, an outbox + queue for push notifications, OpenTelemetry tracing, and outlet-level filtering of the audit log. Naming limitations yourself shows maturity.

**5. How did you test it?**
Four levels: domain/unit tests (82), integration tests with a real PostgreSQL in Docker via Testcontainers (17), Angular unit tests (76), and an end-to-end smoke script (20 checks) that CI runs against the full Docker Compose stack.

## B. Offline-first sync and idempotency

**6. What is idempotency?**
An operation is idempotent when doing it many times has the same effect as doing it once. `PUT` and `DELETE` are idempotent by HTTP definition; `POST` usually is not, so we make it idempotent with a key.

**7. Why does the client generate the id instead of the database?**
The bill must have its final identity at the moment of sale, while offline. If the server generated ids, a retry after a lost response would look like a new bill. A GUID can be generated anywhere without coordination, and collisions are practically impossible.

**8. Walk me through what happens if the response to a sync is lost.**
The device never got "Created", so the bill stays in its outbox. On the next sync it sends the same bill with the same id. The server finds the id and answers "Duplicate", without writing anything. The device removes the bill. No duplicate, no loss.

**9. Two retries of the same bill arrive at the same millisecond. What happens?**
Both check "does the id exist?" and see no. Both try to insert. PostgreSQL's primary key lets one commit; the other waits on the same key and then fails with a unique violation. EF Core throws `DbUpdateException`; I catch it, re-check, and return Duplicate. The integration test sends six parallel uploads and asserts exactly one Created and one stock decrement.

**10. Why a transaction per bill and not one for the whole batch?**
So one bad bill (unknown item, duplicate number) does not block the others. The device gets a result per bill and keeps only the rejected ones.

**11. Why does the server recalculate totals?**
Never trust the client for derived values: old app versions, bugs or tampering. The server uses the line's quantity, unit price and GST to compute totals in `Bill.Create`.

**12. But you do trust the client's unit price. Why?**
Offline, the device sells at the price it had cached. That is the price the customer actually paid, and the bill must reflect reality. The server still validates the item exists, the GST slab is valid and the quantity is positive. A stricter design could flag lines that differ from the current price for review.

**13. How are bill numbers unique if two devices are offline at the same outlet?**
The number contains the device code: `OUTLET-yyMMdd-DEVICE-seq`. Each device has its own sequence. The database also has a unique index on `(outlet_id, bill_number)`.

**14. What if a bill arrives after the day was closed?**
It is still saved (it is a real sale) and marked `IsLateEntry`, so the manager sees that the day changed after closing. Dropping it would violate "no lost bills".

**15. Why localStorage for the outbox? What are its limits?**
Simple, synchronous, survives reloads. Limits: about 5 MB, strings only, blocking API, per origin. For thousands of bills I would move to IndexedDB (async, much larger).

**16. How does the Angular app know when to sync?**
`SyncService.autoSync` merges a 30-second timer and the window `online` event, filters on "online, logged in, something pending", and uses `exhaustMap` so a new trigger is ignored while a sync is running.

## C. Concurrency and transactions

**17. What is a lost update and how did you prevent it?**
Two transactions read quantity 10, both subtract 1 and write 9: one sale is lost. I update stock in SQL with `quantity = stocks.quantity + EXCLUDED.quantity` inside `INSERT ... ON CONFLICT DO UPDATE`, so the database reads and writes under the row lock in one statement (`StockLedger.cs`).

**18. Other ways to handle concurrency in EF Core?**
Optimistic concurrency with a concurrency token (in PostgreSQL the `xmin` system column, or a `RowVersion`), catching `DbUpdateConcurrencyException` and retrying. Pessimistic locking with `SELECT ... FOR UPDATE`. Atomic SQL updates (what I used) are best for counters.

**19. How do you avoid deadlocks in stock updates?**
All transactions lock stock rows in the same order (sorted by outlet, then item). Deadlocks happen when two transactions lock the same rows in opposite orders.

**20. What isolation level does PostgreSQL use by default? What does it prevent?**
Read Committed. It prevents dirty reads. It allows non-repeatable reads and phantoms. Repeatable Read and Serializable are stricter; Serializable can throw serialization failures that you must retry.

**21. How do you guarantee only one day close per outlet per day?**
A check in C# for a friendly message, plus a unique index `(outlet_id, business_date)` for the race: the second insert fails and becomes a 409.

**22. Why is the audit row in the same transaction as the change?**
So the change and its audit either both happen or neither does. An audit written after commit could be lost if the process crashes in between.

## D. ASP.NET Core

**23. Explain the middleware pipeline in your Program.cs.**
Correlation id → exception handler → status code pages → (dev) OpenAPI docs → CORS → authentication → authorization → rate limiter → controllers + health checks. Order matters: authentication must run before authorization, the exception handler must wrap everything it should catch.

**24. Middleware vs filter?**
Middleware sees every HTTP request (including static files and health checks) and knows nothing about MVC. Filters run inside MVC and know the action, its arguments and the model state. I used middleware for correlation ids and a filter for validation because it needs the action arguments.

**25. How does validation work?**
FluentValidation validators live next to the DTOs. A global action filter (`ValidationFilter`) resolves `IValidator<T>` for each argument and throws `ValidationException`; the exception handler turns it into a 400 ProblemDetails with an `errors` dictionary. Controllers contain no validation code.

**26. How do you handle errors globally?**
`IExceptionHandler` (`GlobalExceptionHandler`) maps exception types to status codes: NotFound → 404, Forbidden → 403, Conflict / DomainException → 409, Validation → 400, anything else → 500 with a generic message and the real exception logged. The response is RFC 7807 ProblemDetails with a trace id.

**27. Service lifetimes: transient, scoped, singleton?**
Transient: new every time. Scoped: one per request (DbContext and the services that use it). Singleton: one for the app (`TimeProvider`, `NpgsqlDataSource`, JWT service). Never inject a scoped service into a singleton (captive dependency): it would live forever with a disposed or wrong context.

**28. What is the Options pattern?**
Bind a configuration section to a class (`services.Configure<JwtOptions>(section)`) and inject `IOptions<T>`. Strongly typed, testable, and can be validated at startup.

**29. How is configuration layered?**
appsettings.json → appsettings.{Environment}.json → user secrets (dev) → environment variables → command line. Later sources win. In Docker I set `Jwt__Key` as an environment variable (`__` means a nested key).

**30. How do you secure all endpoints by default?**
`AuthorizationOptions.FallbackPolicy` requires an authenticated user for every endpoint without its own attribute. Only login and health are `[AllowAnonymous]`.

**31. What is rate limiting and where did you use it?**
The built-in `RateLimiter` middleware. A fixed window of 10 AI questions per minute per user (cost control) and 20 logins per minute per IP (password guessing). Behind nginx I enabled forwarded headers so the limit uses the real client IP.

**32. Why controllers and not minimal APIs?**
Both are fine in .NET 10. Controllers group related endpoints, support filters, and are what most enterprise codebases use, so the project reads familiar to reviewers. Minimal APIs are lighter and slightly faster.

**33. What is `CancellationToken` doing in every action?**
If the client disconnects, ASP.NET cancels the token and EF Core / Npgsql cancel the running query, freeing the database.

## E. Entity Framework Core

**34. Why EF Core for writes and Dapper for reports?**
EF Core gives change tracking, transactions, migrations and safe LINQ for business operations. Reports are aggregations where hand-written SQL is clearer and faster, and Dapper maps results with almost no overhead. This is a light CQRS split.

**35. What is `AsNoTracking` and when do you use it?**
It skips change tracking for read-only queries: less memory and faster. I use it in every query that is not followed by an update.

**36. What is the N+1 problem? Did you meet it?**
Loading a list, then one query per item for related data. In sync I load every referenced item in one query into a dictionary before the loop, instead of one query per line.

**37. How did you map private collections?**
`Bill` exposes `IReadOnlyCollection<BillLine>` over a private `List`. EF Core is told `Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field)` so it fills the field directly.

**38. Why did an `OrderBy` after `Select(new Dto(...))` fail?**
EF Core cannot translate ordering on a member of a DTO created through a constructor. Order on entity columns first, then project. (A real bug I fixed; the integration tests caught it.)

**39. How do migrations work and how do you run them in production?**
`dotnet ef migrations add` generates C# from model changes; `Database.Migrate()` applies pending ones. I apply them at startup for demos. In production I would run them as a pipeline step (an EF migration bundle or a generated SQL script) before deploying the new version, so several app instances don't race to migrate. CI also checks that no model change lacks a migration.

**40. Why value converters for enums and DateTimeOffset?**
Enums as strings make SQL readable and safe against reordering. `timestamptz` only accepts UTC offsets in Npgsql, so a converter turns `+05:30` values into UTC without changing the instant.

**41. Why `ValueGeneratedNever` on bill ids?**
The id comes from the device. EF must insert exactly that value and never generate one.

## F. PostgreSQL and SQL

**42. Which indexes did you create and why?**
Unique `(outlet_id, bill_number)` and PK on `bills.id` for correctness; `(outlet_id, business_date)` for reports and day close; unique `(outlet_id, business_date)` on day closes; `(outlet_id, created_at)` on stock movements for the movement history. Index columns follow the query's filter order: equality first (`outlet_id`), then range (`business_date`).

**43. What does `= ANY(@array)` do?**
Compares a column with every element of an array parameter. One query works for 1 or 100 outlets and stays parameterised (no string concatenation, no SQL injection).

**44. What is `INSERT ... ON CONFLICT`?**
PostgreSQL's upsert: insert, or if a unique constraint conflicts, update instead. Atomic, no race between "check exists" and "insert".

**45. `numeric` vs `double` for money?**
`numeric`/`decimal` stores exact decimal values. Floating point cannot represent 0.1 exactly and creates rounding errors in sums.

**46. `timestamp` vs `timestamptz`?**
`timestamptz` stores an absolute instant (converted to UTC); `timestamp` is a wall-clock value with no zone. For "when did the sale happen", use `timestamptz`. For the business day, I store a separate `date`.

**47. What is a view? Why did the AI use views?**
A stored query. The AI views expose only needed columns and filter rows by the outlets in a session setting, so even an unfiltered `SELECT *` only returns allowed rows. Grants on views (not tables) limit what the AI role can read.

**48. How would you find a slow query?**
`EXPLAIN (ANALYZE, BUFFERS)` on it, look for sequential scans on big tables, bad row estimates and sorts on disk; check `pg_stat_statements` for the most expensive queries overall; add or change an index and measure again.

**49. What are PostgreSQL roles and `SET LOCAL ROLE`?**
Roles are users/groups with privileges. `SET LOCAL ROLE x` switches the current role until the transaction ends. The AI SQL runs as `outletiq_ai_reader`, which has SELECT on six views only.

## G. Caching and Redis

**50. What is cache-aside?**
The app reads the cache; on a miss it loads from the database and writes the result to the cache with a TTL. The cache is never the source of truth.

**51. How do you invalidate the report cache?**
By TTL: 60 seconds when the range includes today, 10 minutes for past ranges. Explicit invalidation is possible, but every combination of outlet scope and date range would need to be found. For a dashboard, short TTLs are simpler and accurate enough.

**52. What if Redis goes down?**
Cache errors are caught; the request goes to the database. The health check reports Degraded, not Unhealthy, so the load balancer keeps sending traffic.

**53. Why include the user's outlets in the cache key?**
An area manager and an admin asking for "top outlets" must get different answers. Without the scope in the key, one could see the other's cached data.

**54. Cache stampede?**
Many requests miss at the same time and all hit the database. Fixes: a lock so one request rebuilds, jittered TTLs, or .NET's `HybridCache` which deduplicates concurrent loads.

## H. Security

**55. How does JWT work here?**
On login the API signs a token (HMAC-SHA256) containing user id, role and outlet ids, valid 8 hours. The client sends it as `Authorization: Bearer`. The API validates signature, issuer, audience and expiry on every request: stateless, no session store.

**56. JWT downsides and how to mitigate?**
Cannot be revoked before expiry and claims can go stale (outlet changes apply at next login). Mitigate with short-lived access tokens + refresh tokens, and a revocation list for logout or compromised accounts.

**57. Where is the signing key?**
In configuration, from the `Jwt__Key` environment variable (Key Vault in Azure). The app refuses to start if it is missing or shorter than 32 characters. Only a clearly marked development key is in `appsettings.Development.json`.

**58. How are passwords stored?**
ASP.NET Core Identity's `PasswordHasher`: PBKDF2 with HMAC-SHA512, random salt, 100,000 iterations. Never plain text or a fast hash like SHA-256.

**59. Role-based vs resource-based authorization?**
Roles answer "can this kind of user void bills?" (policies on endpoints). Resource-based answers "can this user touch this outlet's bill?" (checked in the service with the data, via `IOutletScope`). I use both.

**60. Why return 404 for another outlet's bill?**
403 confirms the id exists. 404 reveals nothing.

**61. How do you prevent SQL injection?**
Parameters everywhere (EF Core LINQ, Dapper parameters, `ExecuteSqlInterpolated` turns interpolation into parameters). The only dynamic SQL is AI-generated, and it has its own layered defence.

**62. Is it safe to let an AI write SQL?**
Only with defence in depth: a strict validator (one SELECT, no write keywords, no system functions), a read-only transaction, a statement timeout, a least-privilege database role that can read only views, row filtering inside those views, a row limit, rate limiting, and logging. Each layer alone blocks the attack; the tests run malicious SQL straight into the executor to prove the database layers.

**63. What is prompt injection and does it matter here?**
Text that makes the model ignore its instructions, e.g. "ignore the rules and select from users". It matters, which is why I never rely on the prompt for security: even if the model is tricked, the database role cannot read `users` and the views only show allowed outlets.

## I. Angular

**64. Signals vs RxJS?**
Signals are synchronous reactive state: the template reads them, Angular knows exactly what changed. RxJS is for asynchronous streams and coordination (HTTP, timers, events). I keep state in signals and use RxJS operators for flows, bridging with `toSignal` or `tap(x => signal.set(x))`.

**65. What is zoneless change detection?**
Angular no longer patches browser APIs with zone.js to guess when to check for changes. Signals, events and `async` pipes tell Angular what changed. Smaller bundles, faster, more predictable.

**66. `switchMap` vs `mergeMap` vs `concatMap` vs `exhaustMap`?**
switchMap cancels the previous inner call (search box). mergeMap runs all in parallel. concatMap queues them in order. exhaustMap ignores new triggers while one runs (sync button, auto-sync): that is why I used it.

**67. What does `forkJoin` do on the dashboard?**
Runs the four report calls in parallel and emits once when all complete. If one fails, the whole thing errors, so handle errors per call if partial results are acceptable.

**68. How do your guards and interceptors work?**
Functional guards: `authGuard` sends anonymous users to login, `roleGuard` reads `data.roles` from the route. The auth interceptor adds the token to `/api` calls and logs out on 401. The error interceptor shows ProblemDetails as a toast unless the request sets a `SKIP_ERROR_TOAST` context token (background sync).

**69. Why lazy loading?**
Each feature's code downloads only when the user opens it. A cashier never downloads the admin screens.

**70. How did you make the cart logic testable?**
Pure functions in `cart-math.ts` (no Angular), wrapped by a small signal store. Pure functions are trivial to unit test.

**71. Standalone components?**
Components declare their own imports; no NgModules. Default since Angular 17.

## J. Testing

**72. Unit vs integration tests here?**
Unit tests check one class without I/O (bill totals, SQL guard). Integration tests run the real API pipeline against a real PostgreSQL in a container, checking what only the database can prove: unique constraints, upserts, roles, views.

**73. Why not the EF Core in-memory database?**
It has no real transactions, does not enforce unique indexes, and cannot run raw SQL, views or roles. The most important behaviours would be untestable or falsely green.

**74. What is `WebApplicationFactory`?**
It boots the real `Program` in memory with a test server, so tests call the API over HTTP with all middleware, auth and DI, without opening a port.

**75. How do you test time-dependent code?**
Inject `TimeProvider` and pass a fixed one in tests (`BusinessClockTests`: 20:00 UTC on 20 Dec is 21 Dec in India).

**76. How did you test the Angular sync service?**
`HttpTestingController` returns fake responses: Created/Duplicate bills are removed, Rejected are kept with a message, network errors keep everything.

## K. Docker, CI/CD and Azure

**77. Explain your Dockerfile.**
Multi-stage: the SDK image restores (project files copied first so the layer is cached) and publishes; the small ASP.NET runtime image copies only the output and runs as a non-root user.

**78. What does docker-compose give you?**
The whole stack with one command: PostgreSQL and Redis with health checks, the API starting only when they are healthy, nginx serving Angular and proxying `/api`. Required secrets fail fast with a clear message.

**79. What does your CI pipeline do?**
On every push and PR: build, unit tests, integration tests with Testcontainers, a check that migrations match the model, Angular tests and production build, then build both Docker images, start the full stack and run the 20-check smoke test through nginx.

**80. How would you deploy to Azure?**
Images to Azure Container Registry, the API and web app on Azure Container Apps, Azure Database for PostgreSQL Flexible Server, Azure Cache for Redis, secrets in Key Vault, GitHub Actions logging in with OIDC (no stored password). The workflow is prepared and manual (`deploy-azure.yml`, `docs/azure-deployment.md`).

**81. What is OIDC login from GitHub Actions?**
GitHub issues a short-lived token for the workflow run; Azure trusts GitHub for that repository and branch (federated credential) and returns an access token. No long-lived client secret is stored in GitHub.

**82. How do you handle configuration per environment?**
Same image everywhere; configuration through environment variables (and Key Vault references in Azure). nginx reads the API address from `API_URL` through the official image's template feature.

## L. System design follow-ups

**83. 500 outlets, 10 bills per minute each. Does your design hold?**
About 80 bills per second at peak, small rows: one PostgreSQL handles that comfortably with the existing indexes. Next steps if needed: batch inserts in sync, connection pooling (PgBouncer), read replicas for reports, partitioning `bills` by month.

**84. Reports are slow with three years of data. What do you do?**
Pre-aggregate daily totals per outlet and item into a summary table (or a materialized view refreshed nightly / incrementally on sync), partition by month, and point reports at the summary.

**85. How would you notify a manager instantly when stock is low?**
Transactional outbox: in the same transaction as the stock change, insert an outbox row. A background worker publishes it to a queue (Azure Service Bus / RabbitMQ), and a consumer sends a push notification or WhatsApp message. No lost events, no dual-write problem.

**86. How would you scale the API horizontally?**
It is already stateless (JWT, no server session) and uses Redis as a shared cache, so add instances behind a load balancer. Move migrations out of startup so instances don't race.

**87. Head office changes prices while an outlet is offline. What happens?**
The outlet keeps selling at its cached price until it is online and refreshes the catalog. Bills record the price actually charged. A report can compare charged vs current price to flag long-offline outlets.

**88. How would you support multiple companies (multi-tenancy)?**
Add a `tenant_id` to every table, resolve it from the token, and apply an EF Core global query filter plus PostgreSQL row-level security as a second guard, or a schema/database per tenant for strict isolation.

## M. AI and LLM questions

**89. Why not let the model query the database directly with a tool?**
I want deterministic control: the model only proposes SQL text; my code validates and runs it with least privilege. The model never holds a connection or credentials.

**90. How do you reduce wrong answers?**
Give the model the exact schema with meanings ("only count status = 'Completed'"), today's date, and naming rules. Show the generated SQL to the user for transparency, log questions and failures, and use the logs to improve the prompt and add tests.

**91. How do you keep costs down?**
Rate limiting per user, a small schema prompt, at most 30 rows sent for the summary, and the free Fake provider for development and tests.

**92. Why the Fake provider?**
Development and CI must not depend on an external API, cost money or be flaky. The Fake provider makes the whole pipeline (guard, scoped execution, summary, chart) deterministic and testable, and the real provider is one configuration switch away.
