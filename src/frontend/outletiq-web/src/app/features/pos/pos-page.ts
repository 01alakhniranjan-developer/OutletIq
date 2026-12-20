import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { catchError, map, Observable, of, startWith, switchMap, tap } from 'rxjs';
import { PosApi } from '@core/api/pos.api';
import { CatalogItemDto, PAYMENT_MODES, PaymentMode } from '@core/models';
import { NotificationService } from '@core/notifications/notification.service';
import { OfflineQueueService } from '@core/offline/offline-queue.service';
import { SyncService } from '@core/offline/sync.service';
import { OutletContextService } from '@core/outlet/outlet-context.service';
import { formatInr } from '@core/utils/money.utils';
import { InrPipe } from '@shared/pipes/inr.pipe';
import { CartStore } from './cart.store';
import { CatalogCacheService } from './catalog-cache.service';
import { CheckoutService } from './checkout.service';

interface CatalogState {
  items: CatalogItemDto[];
  /** Where the items came from: the API, the offline cache, or nothing yet. */
  source: 'live' | 'cache' | 'none' | 'loading';
  savedAt?: string;
}

/**
 * Offline-first point of sale.
 *
 * Flow: catalog (API or cache) -> cart (signals) -> Save bill -> local outbox -> SyncService.
 * Saving never waits for the network, so the queue at the till keeps moving.
 */
@Component({
  selector: 'app-pos-page',
  imports: [InrPipe, DatePipe],
  providers: [CartStore],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './pos-page.html',
  styleUrl: './pos-page.scss',
})
export class PosPage {
  private readonly posApi = inject(PosApi);
  private readonly cache = inject(CatalogCacheService);
  private readonly checkout = inject(CheckoutService);
  private readonly notifications = inject(NotificationService);
  protected readonly outletContext = inject(OutletContextService);
  protected readonly cart = inject(CartStore);
  protected readonly queue = inject(OfflineQueueService);
  protected readonly sync = inject(SyncService);

  protected readonly paymentModes = PAYMENT_MODES;
  protected readonly paymentMode = signal<PaymentMode>('Cash');
  protected readonly search = signal('');
  protected readonly category = signal<string | null>(null);
  protected readonly lastSaved = signal<{ billNumber: string; total: number } | null>(null);
  protected readonly catalog = signal<CatalogState>({ items: [], source: 'loading' });

  protected readonly categories = computed(() =>
    [...new Set(this.catalog().items.map((i) => i.categoryName))].sort((a, b) =>
      a.localeCompare(b),
    ),
  );

  protected readonly visibleItems = computed(() => {
    const term = this.search().trim().toLowerCase();
    const category = this.category();
    return this.catalog().items.filter(
      (item) =>
        (!category || item.categoryName === category) &&
        (!term || item.name.toLowerCase().includes(term) || item.sku.toLowerCase().includes(term)),
    );
  });

  constructor() {
    // Reload the catalog whenever the selected outlet changes. switchMap cancels a
    // slow request for the previous outlet so its answer can never overwrite the new one.
    toObservable(this.outletContext.selectedOutletId)
      .pipe(
        // A cart belongs to one outlet: start empty when the outlet changes.
        tap(() => this.cart.clear()),
        switchMap((outletId) =>
          outletId ? this.loadCatalog(outletId) : of<CatalogState>({ items: [], source: 'none' }),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((state) => this.catalog.set(state));
  }

  /** Shows the cached catalog at once, then replaces it with fresh data when the API answers. */
  private loadCatalog(outletId: string): Observable<CatalogState> {
    const cached = this.cache.get(outletId);
    const fromCache: CatalogState = cached
      ? { items: cached.items, source: 'cache', savedAt: cached.savedAt }
      : { items: [], source: 'loading' };

    return this.posApi.getCatalog(outletId).pipe(
      map((items): CatalogState => {
        const saved = this.cache.save(outletId, items);
        return { items, source: 'live', savedAt: saved.savedAt };
      }),
      // Offline or server down: keep selling from the cache.
      catchError(() => of<CatalogState>(cached ? fromCache : { items: [], source: 'none' })),
      startWith(fromCache),
    );
  }

  protected onSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
  }

  protected saveBill(): void {
    const outlet = this.outletContext.selectedOutlet();
    if (!outlet || this.cart.isEmpty()) {
      return;
    }

    const total = this.cart.totals().grandTotal;
    const bill = this.checkout.saveBill(outlet, this.cart.snapshot(), this.paymentMode());
    this.lastSaved.set({ billNumber: bill.billNumber, total });
    this.cart.clear();
    this.paymentMode.set('Cash');
    this.notifications.success('Bill saved', `${bill.billNumber} · ${formatInr(total)}`);

    // Try to send it right away; if offline it simply waits in the outbox.
    this.sync.syncNow().subscribe();
  }
}
