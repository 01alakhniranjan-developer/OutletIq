import { computed, Injectable, signal } from '@angular/core';
import { CatalogItemDto } from '@core/models';
import { calculateLine, calculateTotals, CartLine, LineAmounts } from './cart-math';

export interface CartLineView extends CartLine {
  amounts: LineAmounts;
}

/**
 * Cart state for the POS screen, built on signals.
 *
 * It is provided by the POS component (not 'root'), so each POS page instance gets
 * a fresh cart and the cart is garbage-collected when the user leaves the page.
 */
@Injectable()
export class CartStore {
  private readonly _lines = signal<CartLine[]>([]);

  readonly lines = computed<CartLineView[]>(() =>
    this._lines().map((line) => ({ ...line, amounts: calculateLine(line) })),
  );
  readonly totals = computed(() => calculateTotals(this._lines()));
  readonly isEmpty = computed(() => this._lines().length === 0);

  add(item: CatalogItemDto): void {
    const existing = this._lines().find((l) => l.itemId === item.itemId);
    if (existing) {
      this.changeQuantity(item.itemId, 1);
      return;
    }
    this._lines.update((lines) => [
      ...lines,
      {
        itemId: item.itemId,
        name: item.name,
        unit: item.unit,
        unitPrice: item.price,
        gstRate: item.gstRate,
        quantity: 1,
      },
    ]);
  }

  /** Adds `delta` (+1 / -1). A line that reaches zero is removed. */
  changeQuantity(itemId: string, delta: number): void {
    this._lines.update((lines) =>
      lines
        .map((l) => (l.itemId === itemId ? { ...l, quantity: l.quantity + delta } : l))
        .filter((l) => l.quantity > 0),
    );
  }

  remove(itemId: string): void {
    this._lines.update((lines) => lines.filter((l) => l.itemId !== itemId));
  }

  clear(): void {
    this._lines.set([]);
  }

  /** Raw lines (without computed amounts) for building the bill. */
  snapshot(): CartLine[] {
    return this._lines();
  }
}
