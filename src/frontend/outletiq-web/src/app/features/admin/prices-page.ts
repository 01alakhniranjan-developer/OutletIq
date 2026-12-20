import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import {
  FormControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { finalize } from 'rxjs';
import { MasterDataApi } from '@core/api/master-data.api';
import { ItemDto, OutletPriceDto } from '@core/models';
import { NotificationService } from '@core/notifications/notification.service';
import { OutletContextService } from '@core/outlet/outlet-context.service';

interface PriceRow {
  itemId: string;
  sku: string;
  itemName: string;
  /** Price before editing; null when the item is not sold at this outlet yet. */
  original: number | null;
  control: FormControl<number | null>;
}

/**
 * Admin / Area manager: set the price of every item at one outlet.
 * Items without a price are listed too, so a price can be added for a new item.
 * Only changed rows are sent in the PUT.
 */
@Component({
  selector: 'app-prices-page',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header">
      <h1>Prices</h1>
      <div class="row">
        <select
          class="input input--sm"
          aria-label="Outlet"
          [formControl]="outletControl"
          (change)="load()"
        >
          @for (outlet of outletContext.outlets(); track outlet.id) {
            <option [value]="outlet.id">{{ outlet.code }} · {{ outlet.name }}</option>
          }
        </select>
        <button type="button" class="btn" [disabled]="saving()" (click)="save()">
          Save changes
        </button>
      </div>
    </div>

    <section class="card table-wrap">
      <p class="muted">
        Prices exclude GST. Leave a price empty to keep the item unpriced at this outlet.
      </p>
      <table class="table">
        <thead>
          <tr>
            <th>SKU</th>
            <th>Item</th>
            <th class="num">Current</th>
            <th class="num">New price (₹)</th>
          </tr>
        </thead>
        <tbody>
          @for (row of rows(); track row.itemId) {
            <tr>
              <td>{{ row.sku }}</td>
              <td>{{ row.itemName }}</td>
              <td class="num">{{ row.original ?? '—' }}</td>
              <td class="num">
                <input
                  class="input input--sm"
                  type="number"
                  min="0"
                  step="0.01"
                  style="width: 120px"
                  [formControl]="row.control"
                />
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="4" class="empty">{{ loading() ? 'Loading…' : 'No items.' }}</td>
            </tr>
          }
        </tbody>
      </table>
    </section>
  `,
})
export class PricesPage {
  private readonly api = inject(MasterDataApi);
  private readonly notifications = inject(NotificationService);
  protected readonly outletContext = inject(OutletContextService);

  protected readonly outletControl = inject(NonNullableFormBuilder).control(
    this.outletContext.selectedOutletId() ?? '',
  );
  protected readonly rows = signal<PriceRow[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  private readonly items = signal<ItemDto[]>([]);

  constructor() {
    this.api.getItems().subscribe({
      next: (items) => {
        this.items.set(items.filter((i) => i.isActive));
        this.load();
      },
      error: () => undefined,
    });
  }

  protected load(): void {
    const outletId = this.outletControl.value;
    if (!outletId) {
      return;
    }
    this.loading.set(true);
    this.api
      .getPrices(outletId)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (prices) => this.rows.set(this.buildRows(prices)),
        error: () => undefined,
      });
  }

  protected save(): void {
    const changed = this.rows()
      .filter((r) => r.control.valid && r.control.value !== null && r.control.value !== r.original)
      .map((r) => ({ itemId: r.itemId, price: Number(r.control.value) }));

    if (changed.length === 0) {
      this.notifications.info('No changes to save');
      return;
    }
    this.saving.set(true);
    this.api
      .updatePrices(this.outletControl.value, { prices: changed })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.notifications.success('Prices saved', `${changed.length} price(s) updated`);
          this.load();
        },
        error: () => undefined,
      });
  }

  /** Merges all active items with the outlet's prices (left join items -> prices). */
  private buildRows(prices: OutletPriceDto[]): PriceRow[] {
    const byItem = new Map(prices.map((p) => [p.itemId, p.price]));
    return this.items().map((item) => {
      const original = byItem.get(item.id) ?? null;
      return {
        itemId: item.id,
        sku: item.sku,
        itemName: item.name,
        original,
        control: new FormControl<number | null>(original, Validators.min(0)),
      };
    });
  }
}
