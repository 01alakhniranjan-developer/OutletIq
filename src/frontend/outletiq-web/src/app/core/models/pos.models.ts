import { IsoDate, PaymentMode, SyncResultStatus } from './common.models';

/** One sellable item at an outlet, as returned by GET /api/pos/catalog. */
export interface CatalogItemDto {
  itemId: string;
  sku: string;
  name: string;
  categoryName: string;
  /** Unit price excluding GST. */
  price: number;
  gstRate: number;
  unit: string;
  stockQuantity: number;
}

export interface SyncBillLineDto {
  itemId: string;
  quantity: number;
  unitPrice: number;
  gstRate: number;
}

/** A bill created on the device. The client owns `id` and `billNumber`. */
export interface SyncBillDto {
  id: string;
  outletId: string;
  billNumber: string;
  businessDate: IsoDate;
  billedAt: string;
  paymentMode: PaymentMode;
  lines: SyncBillLineDto[];
}

export interface SyncBillsRequest {
  deviceId: string;
  /** The API accepts at most 200 bills per call. */
  bills: SyncBillDto[];
}

export interface SyncBillResult {
  id: string;
  billNumber: string;
  status: SyncResultStatus;
  message?: string;
}

export interface SyncBillsResponse {
  results: SyncBillResult[];
}
