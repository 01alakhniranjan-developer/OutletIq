import { StockMovementType } from './common.models';

export interface StockDto {
  outletId: string;
  outletCode: string;
  itemId: string;
  sku: string;
  itemName: string;
  quantity: number;
  reorderLevel: number;
  isLow: boolean;
}

export interface StockInRequest {
  outletId: string;
  reference: string;
  lines: { itemId: string; quantity: number }[];
}

export interface ReorderLevelRequest {
  outletId: string;
  itemId: string;
  reorderLevel: number;
}

export interface StockMovementDto {
  id: string;
  itemName: string;
  quantity: number;
  type: StockMovementType;
  reference: string;
  createdAt: string;
  createdByName: string;
}
