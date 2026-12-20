import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  ReportFilter,
  SalesSummaryDto,
  TopItemDto,
  TopOutletDto,
  WeeklyComparisonDto,
} from '../models';
import { toHttpParams } from '../utils/http.utils';

@Injectable({ providedIn: 'root' })
export class ReportsApi {
  private readonly http = inject(HttpClient);

  salesSummary(filter: ReportFilter): Observable<SalesSummaryDto> {
    return this.http.get<SalesSummaryDto>('/api/reports/sales-summary', {
      params: toHttpParams(filter),
    });
  }

  topOutlets(filter: ReportFilter, top = 5): Observable<TopOutletDto[]> {
    return this.http.get<TopOutletDto[]>('/api/reports/top-outlets', {
      params: toHttpParams({ ...filter, top }),
    });
  }

  topItems(filter: ReportFilter, top = 5): Observable<TopItemDto[]> {
    return this.http.get<TopItemDto[]>('/api/reports/top-items', {
      params: toHttpParams({ ...filter, top }),
    });
  }

  /** Based on today on the server; only the outlet can be filtered. */
  weeklyComparison(outletId?: string): Observable<WeeklyComparisonDto> {
    return this.http.get<WeeklyComparisonDto>('/api/reports/weekly-comparison', {
      params: toHttpParams({ outletId }),
    });
  }
}
