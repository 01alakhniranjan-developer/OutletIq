import { HttpParams } from '@angular/common/http';

/**
 * Builds HttpParams from a plain object, skipping null/undefined/empty values so
 * optional filters (for example `outletId` = "all outlets") are simply left out of the URL.
 */
export function toHttpParams(query: object): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== null && value !== undefined && value !== '') {
      params = params.set(key, String(value));
    }
  }
  return params;
}
