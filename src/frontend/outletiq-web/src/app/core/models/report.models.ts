import { IsoDate, PaymentMode } from './common.models';

/** Filter shared by all report endpoints (`from`/`to` are inclusive business dates). */
export interface ReportFilter {
  from: IsoDate;
  to: IsoDate;
  outletId?: string;
}

export interface PaymentModeSplit {
  paymentMode: PaymentMode;
  amount: number;
  billCount: number;
}

export interface SalesSummaryDto {
  totalSales: number;
  billCount: number;
  averageBillValue: number;
  voidedCount: number;
  byPaymentMode: PaymentModeSplit[];
}

export interface TopOutletDto {
  outletId: string;
  outletCode: string;
  outletName: string;
  totalSales: number;
  billCount: number;
}

export interface TopItemDto {
  itemId: string;
  itemName: string;
  quantity: number;
  totalSales: number;
}

export interface WeeklyComparisonDto {
  days: { dayName: string; thisWeek: number; lastWeek: number }[];
  thisWeekTotal: number;
  lastWeekTotal: number;
  changePercent: number;
}
