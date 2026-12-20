# OutletIQ Web (Angular 22)

Angular front end for OutletIQ, a multi-outlet retail POS with offline billing, reports and an AI assistant.
The HTTP contract is in [`docs/api-contract.md`](../../../docs/api-contract.md).

## Commands

| Task | Command |
|------|---------|
| Install | `npm ci` |
| Dev server (proxies `/api` and `/health` to `http://localhost:5080`) | `npm start` |
| Production build (`dist/outletiq-web/browser`) | `npm run build` |
| Unit tests, watch mode | `npm test` |
| Unit tests, single run (CI) | `npm run test:ci` |
| Docker image (nginx, proxies `/api` to `api:8080`) | `docker build -t outletiq-web .` |

## Structure

```
src/app
├── core/        singletons: models, auth, interceptors, guards, API clients, offline sync
├── shared/      reusable UI: chart (chart.js), INR pipe, pager
├── layout/      shell: top bar + role-based sidebar
└── features/    one folder per lazy-loaded page (pos, dashboard, bills, stock, ...)
```

## Offline billing in one paragraph

The POS caches the outlet catalog in localStorage. Saving a bill creates its UUID and bill number
(`{OUTLET}-{yyMMdd}-{DEVICE}-{seq}`) on the device and writes it to a local outbox.
`SyncService` pushes the outbox to `POST /api/sync/bills` on start-up, every 30 seconds, when the
browser comes back online and on "Sync now". `Created`/`Duplicate` bills are removed, `Rejected` ones
stay flagged for the user, and network errors leave everything in place for the next try.
