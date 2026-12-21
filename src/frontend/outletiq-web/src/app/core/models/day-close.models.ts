import { DayCloseStatus, IsoDate } from './common.models';

export interface DayClosePreviewDto {
  outletId: string;
  businessDate: IsoDate;
  billCount: number;
  voidedCount: number;
  totalSales: number;
  cashSales: number;
  upiSales: number;
  cardSales: number;
  expectedCash: number;
  isClosed: boolean;
}

export interface CloseDayRequest {
  outletId: string;
  businessDate: IsoDate;
  countedCash: number;
  notes?: string;
}

export interface DayCloseDto {
  id: string;
  outletId: string;
  outletCode: string;
  businessDate: IsoDate;
  billCount: number;
  totalSales: number;
  expectedCash: number;
  countedCash: number;
  difference: number;
  status: DayCloseStatus;
  notes?: string;
  closedByName: string;
  closedAt: string;
}
