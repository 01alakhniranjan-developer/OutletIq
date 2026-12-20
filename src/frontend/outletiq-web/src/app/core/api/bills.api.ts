import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { BillDetailDto, BillQuery, BillSummaryDto, PagedResult } from '../models';
import { toHttpParams } from '../utils/http.utils';

@Injectable({ providedIn: 'root' })
export class BillsApi {
  private readonly http = inject(HttpClient);

  search(query: BillQuery): Observable<PagedResult<BillSummaryDto>> {
    return this.http.get<PagedResult<BillSummaryDto>>('/api/bills', {
      params: toHttpParams(query),
    });
  }

  get(id: string): Observable<BillDetailDto> {
    return this.http.get<BillDetailDto>(`/api/bills/${id}`);
  }

  void(id: string, reason: string): Observable<BillDetailDto> {
    return this.http.post<BillDetailDto>(`/api/bills/${id}/void`, { reason });
  }
}
