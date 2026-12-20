# OutletIQ API Contract

This file is the single source of truth for the HTTP contract between the Angular app and the ASP.NET Core API.
All JSON is **camelCase**. Enums travel as **strings**. Dates (`DateOnly`) are `"yyyy-MM-dd"`, timestamps are ISO-8601 with offset.
Money values are JSON numbers rounded to 2 decimals. IDs are UUID strings.

Base URL: `/api` (the Angular dev server and the nginx container proxy `/api` to the backend).

Every endpoint except `POST /api/auth/login` and `GET /health` needs `Authorization: Bearer <token>`.

## Common types

```ts
type Role = 'Cashier' | 'OutletManager' | 'AreaManager' | 'Admin';
type PaymentMode = 'Cash' | 'Upi' | 'Card';
type BillStatus = 'Completed' | 'Voided';
type DayCloseStatus = 'Balanced' | 'Mismatch';
type SyncResultStatus = 'Created' | 'Duplicate' | 'Rejected';
type StockMovementType = 'StockIn' | 'Sale' | 'SaleReversal' | 'Adjustment';

interface PagedResult<T> { items: T[]; page: number; pageSize: number; totalCount: number; }

// Errors use RFC 7807 ProblemDetails
interface ProblemDetails {
  title: string; status: number; detail?: string;
  errors?: Record<string, string[]>; // validation errors (400)
  traceId?: string;
}
```

Status codes: `400` validation, `401` not signed in, `403` role or outlet not allowed, `404` not found, `409` business conflict (e.g. day already closed), `429` rate limited (AI endpoint).

## Roles and outlet scope

| Role | Outlets they can see | Extra powers |
|------|---------------------|--------------|
| Cashier | the one outlet they are assigned to | create bills |
| OutletManager | their assigned outlet | void bills, stock-in, reorder levels, day close |
| AreaManager | all outlets assigned to them | everything an outlet manager can do for those outlets, set prices, audit log |
| Admin | all outlets | master data (outlets, categories, items), users |

Any request for an outlet outside the caller's scope returns `403`.

## Auth

`POST /api/auth/login`
```ts
// request
{ userName: string; password: string; }
// response 200
interface LoginResponse { accessToken: string; expiresAt: string; user: CurrentUser; }
interface CurrentUser {
  id: string; userName: string; fullName: string; role: Role;
  outlets: OutletRef[]; // outlets this user may access
}
interface OutletRef { id: string; code: string; name: string; }
```
Wrong credentials: `401`.

`GET /api/auth/me` → `CurrentUser`

## Master data

`GET /api/outlets` → `OutletDto[]` (only outlets in scope)
```ts
interface OutletDto { id: string; code: string; name: string; city: string; area: string; isActive: boolean; }
```
`POST /api/outlets` (Admin) body `{ code, name, city, area }` → `201 OutletDto`
`PUT /api/outlets/{id}` (Admin) body `{ name, city, area, isActive }` → `OutletDto`

`GET /api/categories` → `CategoryDto[]` — `{ id, name }`
`POST /api/categories` (Admin) body `{ name }` → `201 CategoryDto`

`GET /api/items` → `ItemDto[]`
```ts
interface ItemDto { id: string; sku: string; name: string; categoryId: string; categoryName: string; gstRate: number; unit: string; isActive: boolean; }
```
`POST /api/items` (Admin) body `{ sku, name, categoryId, gstRate, unit }` → `201 ItemDto` (gstRate is one of 0, 5, 18, 40 — the GST slabs since September 2025)
`PUT /api/items/{id}` (Admin) body `{ name, categoryId, gstRate, unit, isActive }` → `ItemDto`

`GET /api/outlets/{outletId}/prices` → `OutletPriceDto[]`
```ts
interface OutletPriceDto { itemId: string; sku: string; itemName: string; price: number; } // price excludes GST
```
`PUT /api/outlets/{outletId}/prices` (Admin, AreaManager) body `{ prices: { itemId: string; price: number }[] }` → `204`

## POS

`GET /api/pos/catalog?outletId=` → `CatalogItemDto[]` — active items that have a price at this outlet. The Angular POS caches this for offline use.
```ts
interface CatalogItemDto { itemId: string; sku: string; name: string; categoryName: string; price: number; gstRate: number; unit: string; stockQuantity: number; }
```

## Bills and offline sync

The **client generates the bill `id` (UUID v4) and the `billNumber`** at the time of sale, so a bill made offline already has its final identity.
Bill number format: `{OUTLETCODE}-{yyMMdd}-{DEVICECODE}-{seq 4 digits}`, e.g. `PAT01-261220-D1-0007`.

`POST /api/sync/bills` (Cashier and above)
```ts
// request
interface SyncBillsRequest { deviceId: string; bills: SyncBillDto[]; } // max 200 bills per call
interface SyncBillDto {
  id: string; outletId: string; billNumber: string;
  businessDate: string; billedAt: string; paymentMode: PaymentMode;
  lines: { itemId: string; quantity: number; unitPrice: number; gstRate: number; }[];
}
// response 200
interface SyncBillsResponse { results: SyncBillResult[]; }
interface SyncBillResult { id: string; billNumber: string; status: SyncResultStatus; message?: string; }
```
Rules:
- Same `id` sent again → `Duplicate` (safe to retry; nothing is created twice).
- Different `id` with an existing `billNumber` for that outlet → `Rejected`.
- Each bill is saved in its own transaction, so one bad bill never blocks the rest.
- The server recalculates all totals from the lines. Stock is decremented and may go negative (the sale already happened physically).
- A bill whose business date is already day-closed is still accepted and marked `isLateEntry = true`.

`GET /api/bills?outletId=&from=&to=&status=&page=1&pageSize=20` → `PagedResult<BillSummaryDto>` (`outletId` optional = all in scope; `from`/`to` are business dates)
```ts
interface BillSummaryDto {
  id: string; outletId: string; outletCode: string; billNumber: string; businessDate: string; billedAt: string;
  paymentMode: PaymentMode; status: BillStatus; grandTotal: number; itemCount: number; cashierName: string; isLateEntry: boolean;
}
```
`GET /api/bills/{id}` → `BillDetailDto`
```ts
interface BillDetailDto extends BillSummaryDto {
  subTotal: number; taxTotal: number;
  lines: { itemId: string; itemName: string; quantity: number; unitPrice: number; gstRate: number; taxAmount: number; lineTotal: number; }[];
  voidedAt?: string; voidedByName?: string; voidReason?: string;
}
```
`POST /api/bills/{id}/void` (OutletManager and above) body `{ reason: string }` → `BillDetailDto`
Voiding never deletes. It sets the status to `Voided`, puts stock back and writes an audit entry. A bill on a closed day cannot be voided (`409`).

## Stock

`GET /api/stock?outletId=` → `StockDto[]`
```ts
interface StockDto { outletId: string; outletCode: string; itemId: string; sku: string; itemName: string; quantity: number; reorderLevel: number; isLow: boolean; }
```
`GET /api/stock/low` → `StockDto[]` — low-stock rows across all outlets in scope (quantity <= reorderLevel).
`POST /api/stock/in` (OutletManager and above) body `{ outletId: string; reference: string; lines: { itemId: string; quantity: number }[] }` → `204`
`PUT /api/stock/reorder-level` (OutletManager and above) body `{ outletId, itemId, reorderLevel }` → `204`
`GET /api/stock/movements?outletId=&itemId=&page=&pageSize=` → `PagedResult<StockMovementDto>`
```ts
interface StockMovementDto { id: string; itemName: string; quantity: number; type: StockMovementType; reference: string; createdAt: string; createdByName: string; }
```

## Day close

`GET /api/day-close/preview?outletId=&businessDate=` → `DayClosePreviewDto`
```ts
interface DayClosePreviewDto {
  outletId: string; businessDate: string; billCount: number; voidedCount: number;
  totalSales: number; cashSales: number; upiSales: number; cardSales: number;
  expectedCash: number; isClosed: boolean;
}
```
`POST /api/day-close` (OutletManager and above) body `{ outletId, businessDate, countedCash: number, notes?: string }` → `201 DayCloseDto`
Closing the same outlet and date twice → `409`.
```ts
interface DayCloseDto {
  id: string; outletId: string; outletCode: string; businessDate: string;
  billCount: number; totalSales: number; expectedCash: number; countedCash: number; difference: number;
  status: DayCloseStatus; notes?: string; closedByName: string; closedAt: string;
}
```
`GET /api/day-close?outletId=&from=&to=` → `DayCloseDto[]`

## Reports (head office, cached in Redis)

All take `from`, `to` (business dates, inclusive) and optional `outletId`. Results cover only outlets in scope.

`GET /api/reports/sales-summary` →
```ts
interface SalesSummaryDto { totalSales: number; billCount: number; averageBillValue: number; voidedCount: number;
  byPaymentMode: { paymentMode: PaymentMode; amount: number; billCount: number; }[]; }
```
`GET /api/reports/top-outlets?top=5` → `{ outletId: string; outletCode: string; outletName: string; totalSales: number; billCount: number; }[]`
`GET /api/reports/top-items?top=5` → `{ itemId: string; itemName: string; quantity: number; totalSales: number; }[]`
`GET /api/reports/weekly-comparison` (only `outletId` optional; based on today) →
```ts
interface WeeklyComparisonDto { days: { dayName: string; thisWeek: number; lastWeek: number; }[]; thisWeekTotal: number; lastWeekTotal: number; changePercent: number; }
```

## AI assistant

`POST /api/ai/ask` (OutletManager and above; rate limited) body `{ question: string }` →
```ts
interface AiAnswerDto {
  question: string; answer: string; sql: string;
  columns: string[]; rows: (string | number | null)[][];
  chart?: { type: 'bar' | 'line'; labelColumn: string; valueColumn: string; };
}
```
The generated SQL is checked (single read-only `SELECT`), run in a read-only transaction under a database role that can only read `ai_*` views, and those views only return rows for the caller's outlets.

## Audit and users

`GET /api/audit?entityName=&from=&to=&page=&pageSize=` (AreaManager, Admin) → `PagedResult<AuditLogDto>`
```ts
interface AuditLogDto { id: string; entityName: string; entityId: string; action: string; userName: string; timestamp: string; details?: string; }
```
`GET /api/users` (Admin) → `UserDto[]` — `{ id, userName, fullName, role, isActive, outlets: OutletRef[] }`
`POST /api/users` (Admin) body `{ userName, fullName, password, role, outletIds: string[] }` → `201 UserDto`

## Health

`GET /health` → `200 Healthy` when PostgreSQL and Redis are reachable.
