import { computed, Injectable, signal } from '@angular/core';
import { SyncBillDto } from '../models';
import { storage } from '../utils/storage';

export type QueuedBillState = 'Pending' | 'Rejected';

/** A bill waiting in the local outbox, plus a little data for display. */
export interface QueuedBill {
  bill: SyncBillDto;
  grandTotal: number;
  queuedAt: string;
  state: QueuedBillState;
  /** Server message for a rejected bill. */
  message?: string;
}

const OUTBOX_KEY = 'outbox';

/**
 * The local outbox (the "Outbox pattern" on the client).
 *
 * Saving a bill never calls the API directly: it is written here first, so a sale
 * is never lost when the network drops. SyncService later drains this queue.
 * Every change is written straight to localStorage so a crash or reload keeps the data.
 */
@Injectable({ providedIn: 'root' })
export class OfflineQueueService {
  private readonly _items = signal<QueuedBill[]>(storage.get<QueuedBill[]>(OUTBOX_KEY, []));

  readonly items = this._items.asReadonly();
  readonly pending = computed(() => this._items().filter((q) => q.state === 'Pending'));
  readonly rejected = computed(() => this._items().filter((q) => q.state === 'Rejected'));
  readonly pendingCount = computed(() => this.pending().length);

  enqueue(bill: SyncBillDto, grandTotal: number): void {
    // Guard against double-click saving the same bill twice.
    if (this._items().some((q) => q.bill.id === bill.id)) {
      return;
    }
    this.write([
      ...this._items(),
      { bill, grandTotal, queuedAt: new Date().toISOString(), state: 'Pending' },
    ]);
  }

  /** Removes bills the server has accepted (Created or Duplicate). */
  remove(ids: readonly string[]): void {
    const toRemove = new Set(ids);
    this.write(this._items().filter((q) => !toRemove.has(q.bill.id)));
  }

  /** Keeps a bill but flags it so the user can see why the server refused it. */
  markRejected(id: string, message?: string): void {
    this.write(
      this._items().map((q) =>
        q.bill.id === id
          ? { ...q, state: 'Rejected' as const, message: message ?? 'Rejected by server' }
          : q,
      ),
    );
  }

  /** Lets the user throw away a rejected bill after reading the reason. */
  discard(id: string): void {
    this.remove([id]);
  }

  private write(items: QueuedBill[]): void {
    storage.set(OUTBOX_KEY, items);
    this._items.set(items);
  }
}
