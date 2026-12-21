import { Injectable } from '@angular/core';
import { CatalogItemDto } from '@core/models';
import { storage } from '@core/utils/storage';

export interface CachedCatalog {
  savedAt: string;
  items: CatalogItemDto[];
}

/**
 * Keeps the last catalog per outlet in localStorage so the POS can open and bill
 * while offline. localStorage is fine for a few hundred items; a very large
 * catalog would move to IndexedDB.
 */
@Injectable({ providedIn: 'root' })
export class CatalogCacheService {
  get(outletId: string): CachedCatalog | null {
    return storage.get<CachedCatalog | null>(this.key(outletId), null);
  }

  save(outletId: string, items: CatalogItemDto[]): CachedCatalog {
    const entry: CachedCatalog = { savedAt: new Date().toISOString(), items };
    storage.set(this.key(outletId), entry);
    return entry;
  }

  private key(outletId: string): string {
    return `catalog.${outletId}`;
  }
}
