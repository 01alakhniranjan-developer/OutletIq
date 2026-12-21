import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CloseDayRequest, DayCloseDto, DayClosePreviewDto } from '../models';

@Injectable({ providedIn: 'root' })
export class DayCloseApi {
  private readonly http = inject(HttpClient);

  preview(outletId: string, businessDate: string): Observable<DayClosePreviewDto> {
    return this.http.get<DayClosePreviewDto>('/api/day-close/preview', {
      params: { outletId, businessDate },
    });
  }

  close(body: CloseDayRequest): Observable<DayCloseDto> {
    return this.http.post<DayCloseDto>('/api/day-close', body);
  }

  history(outletId: string, from: string, to: string): Observable<DayCloseDto[]> {
    return this.http.get<DayCloseDto[]>('/api/day-close', { params: { outletId, from, to } });
  }
}
