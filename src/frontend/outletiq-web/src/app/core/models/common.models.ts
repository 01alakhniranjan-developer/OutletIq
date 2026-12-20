/**
 * Shared types used across the whole API contract (docs/api-contract.md).
 * Enums travel as strings, so string-literal union types are a perfect fit:
 * they cost nothing at runtime and the compiler checks every comparison.
 */
export type Role = 'Cashier' | 'OutletManager' | 'AreaManager' | 'Admin';
export type PaymentMode = 'Cash' | 'Upi' | 'Card';
export type BillStatus = 'Completed' | 'Voided';
export type DayCloseStatus = 'Balanced' | 'Mismatch';
export type SyncResultStatus = 'Created' | 'Duplicate' | 'Rejected';
export type StockMovementType = 'StockIn' | 'Sale' | 'SaleReversal' | 'Adjustment';

export const ALL_ROLES: readonly Role[] = ['Cashier', 'OutletManager', 'AreaManager', 'Admin'];
export const PAYMENT_MODES: readonly PaymentMode[] = ['Cash', 'Upi', 'Card'];
/** GST slabs accepted by the API for an item (rates since the September 2025 GST rationalisation). */
export const GST_RATES: readonly number[] = [0, 5, 18, 40];

/** Roles that can manage an outlet (void bills, stock-in, day close, AI). */
export const MANAGER_ROLES: readonly Role[] = ['OutletManager', 'AreaManager', 'Admin'];
/** Head-office roles (audit log, prices). */
export const HEAD_OFFICE_ROLES: readonly Role[] = ['AreaManager', 'Admin'];

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

/** RFC 7807 error body returned by the API. */
export interface ProblemDetails {
  title: string;
  status: number;
  detail?: string;
  errors?: Record<string, string[]>;
  traceId?: string;
}

/** Date-only values are exchanged as `yyyy-MM-dd` strings. */
export type IsoDate = string;
