import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { SKIP_ERROR_TOAST } from '../http/error.interceptor';
import { CatalogItemDto } from '../models';

@Injectable({ providedIn: 'root' })
export class PosApi {
  private readonly http = inject(HttpClient);

  /** Errors are handled by the POS page, which falls back to the cached catalog. */
  getCatalog(outletId: string): Observable<CatalogItemDto[]> {
    return this.http.get<CatalogItemDto[]>('/api/pos/catalog', {
      params: { outletId },
      context: new HttpContext().set(SKIP_ERROR_TOAST, true),
    });
  }
}
