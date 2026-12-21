import { TestBed } from '@angular/core/testing';
import { DeviceService } from '@core/offline/device.service';
import { OfflineQueueService } from '@core/offline/offline-queue.service';
import { CheckoutService } from './checkout.service';

describe('CheckoutService', () => {
  let checkout: CheckoutService;
  let queue: OfflineQueueService;
  const outlet = { id: 'outlet-1', code: 'PAT01', name: 'Patna Airport' };
  const lines = [
    { itemId: 'i1', name: 'Tea', unit: 'cup', unitPrice: 20, gstRate: 5, quantity: 2 },
    { itemId: 'i2', name: 'Sandwich', unit: 'pcs', unitPrice: 100, gstRate: 18, quantity: 1 },
  ];

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [{ provide: DeviceService, useValue: { deviceId: 'device-1', deviceCode: 'D1' } }],
    });
    checkout = TestBed.inject(CheckoutService);
    queue = TestBed.inject(OfflineQueueService);
  });

  it('builds a bill with a client-side id, number and local business date, and queues it', () => {
    const now = new Date(2026, 11, 20, 23, 30); // late evening local time
    const bill = checkout.saveBill(outlet, lines, 'Upi', now);

    expect(bill.id).toMatch(/^[0-9a-f-]{36}$/);
    expect(bill.billNumber).toBe('PAT01-261220-D1-0001');
    expect(bill.businessDate).toBe('2026-12-20');
    expect(bill.billedAt).toBe(now.toISOString());
    expect(bill.paymentMode).toBe('Upi');
    expect(bill.lines).toEqual([
      { itemId: 'i1', quantity: 2, unitPrice: 20, gstRate: 5 },
      { itemId: 'i2', quantity: 1, unitPrice: 100, gstRate: 18 },
    ]);

    expect(queue.pending()[0].bill).toEqual(bill);
    expect(queue.pending()[0].grandTotal).toBe(42 + 118);
  });

  it('gives every bill a new id and the next sequence number', () => {
    const first = checkout.saveBill(outlet, lines, 'Cash');
    const second = checkout.saveBill(outlet, lines, 'Cash');

    expect(first.id).not.toBe(second.id);
    expect(second.billNumber.endsWith('-0002')).toBe(true);
    expect(queue.pendingCount()).toBe(2);
  });

  it('refuses an empty cart', () => {
    expect(() => checkout.saveBill(outlet, [], 'Cash')).toThrow();
  });
});
