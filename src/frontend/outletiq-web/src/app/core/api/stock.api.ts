import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  PagedResult,
  ReorderLevelRequest,
  StockDto,
  StockInRequest,
  StockMovementDto,
} from '../models';
import { toHttpParams } from '../utils/http.utils';

@Injectable({ providedIn: 'root' })
export class StockApi {
  private readonly http = inject(HttpClient);

  getStock(outletId: string): Observable<StockDto[]> {
    return this.http.get<StockDto[]>('/api/stock', { params: { outletId } });
  }

  getLowStock(): Observable<StockDto[]> {
    return this.http.get<StockDto[]>('/api/stock/low');
  }

  stockIn(body: StockInRequest): Observable<void> {
    return this.http.post<void>('/api/stock/in', body);
  }

  setReorderLevel(body: ReorderLevelRequest): Observable<void> {
    return this.http.put<void>('/api/stock/reorder-level', body);
  }

  getMovements(query: {
    outletId: string;
    itemId?: string;
    page: number;
    pageSize: number;
  }): Observable<PagedResult<StockMovementDto>> {
    return this.http.get<PagedResult<StockMovementDto>>('/api/stock/movements', {
      params: toHttpParams(query),
    });
  }
}
