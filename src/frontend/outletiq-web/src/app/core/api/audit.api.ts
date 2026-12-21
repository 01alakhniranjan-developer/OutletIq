import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { AuditLogDto, AuditQuery, PagedResult } from '../models';
import { toHttpParams } from '../utils/http.utils';

@Injectable({ providedIn: 'root' })
export class AuditApi {
  private readonly http = inject(HttpClient);

  search(query: AuditQuery): Observable<PagedResult<AuditLogDto>> {
    return this.http.get<PagedResult<AuditLogDto>>('/api/audit', { params: toHttpParams(query) });
  }
}
