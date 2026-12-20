import { BillStatus, IsoDate, PaymentMode } from './common.models';

export interface BillSummaryDto {
  id: string;
  outletId: string;
  outletCode: string;
  billNumber: string;
  businessDate: IsoDate;
  billedAt: string;
  paymentMode: PaymentMode;
  status: BillStatus;
  grandTotal: number;
  itemCount: number;
  cashierName: string;
  isLateEntry: boolean;
}

export interface BillLineDto {
  itemId: string;
  itemName: string;
  quantity: number;
  unitPrice: number;
  gstRate: number;
  taxAmount: number;
  lineTotal: number;
}

export interface BillDetailDto extends BillSummaryDto {
  subTotal: number;
  taxTotal: number;
  lines: BillLineDto[];
  voidedAt?: string;
  voidedByName?: string;
  voidReason?: string;
}

export interface BillQuery {
  outletId?: string;
  from?: IsoDate;
  to?: IsoDate;
  status?: BillStatus;
  page: number;
  pageSize: number;
}
