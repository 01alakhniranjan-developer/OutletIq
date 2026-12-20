import { inject, Injectable } from '@angular/core';
import { OutletRef, PaymentMode, SyncBillDto } from '@core/models';
import { BillNumberService } from '@core/offline/bill-number.service';
import { OfflineQueueService } from '@core/offline/offline-queue.service';
import { toIsoDate } from '@core/utils/date.utils';
import { calculateTotals, CartLine } from './cart-math';

/**
 * Turns a cart into a bill and puts it in the outbox.
 *
 * The bill gets its *final* identity here, on the device: a UUID and a bill number.
 * That is what lets a cashier keep billing with no network, and lets the server
 * de-duplicate safely when the same bill is synced twice.
 */
@Injectable({ providedIn: 'root' })
export class CheckoutService {
  private readonly billNumbers = inject(BillNumberService);
  private readonly queue = inject(OfflineQueueService);

  saveBill(
    outlet: OutletRef,
    lines: readonly CartLine[],
    paymentMode: PaymentMode,
    now = new Date(),
  ): SyncBillDto {
    if (lines.length === 0) {
      throw new Error('Cannot save an empty bill.');
    }

    const bill: SyncBillDto = {
      id: crypto.randomUUID(),
      outletId: outlet.id,
      billNumber: this.billNumbers.next(outlet.code, now),
      businessDate: toIsoDate(now),
      billedAt: now.toISOString(),
      paymentMode,
      lines: lines.map((l) => ({
        itemId: l.itemId,
        quantity: l.quantity,
        unitPrice: l.unitPrice,
        gstRate: l.gstRate,
      })),
    };

    this.queue.enqueue(bill, calculateTotals(lines).grandTotal);
    return bill;
  }
}
