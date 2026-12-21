import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SyncBillsRequest, SyncBillsResponse } from '../models';
import { makeBill } from '../testing/test-data';
import { DeviceService } from './device.service';
import { OfflineQueueService } from './offline-queue.service';
import { SyncOutcome, SyncService } from './sync.service';

describe('SyncService', () => {
  let sync: SyncService;
  let queue: OfflineQueueService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: DeviceService, useValue: { deviceId: 'device-1', deviceCode: 'D1' } },
      ],
    });
    sync = TestBed.inject(SyncService);
    queue = TestBed.inject(OfflineQueueService);
    http = TestBed.inject(HttpTestingController);

    queue.enqueue(makeBill('1'), 118);
    queue.enqueue(makeBill('2'), 118);
    queue.enqueue(makeBill('3'), 118);
  });

  afterEach(() => http.verify());

  function runSync(): {
    outcome: () => SyncOutcome | undefined;
    request: SyncBillsRequest;
    flush: (body: SyncBillsResponse) => void;
  } {
    let outcome: SyncOutcome | undefined;
    sync.syncNow().subscribe((o) => (outcome = o));
    const req = http.expectOne('/api/sync/bills');
    expect(req.request.method).toBe('POST');
    return { outcome: () => outcome, request: req.request.body, flush: (body) => req.flush(body) };
  }

  it('sends all pending bills with the device id', () => {
    const { request, flush } = runSync();

    expect(request.deviceId).toBe('device-1');
    expect(request.bills.map((b) => b.id)).toEqual(['1', '2', '3']);
    expect(sync.isSyncing()).toBe(true);

    flush({ results: [] });
    expect(sync.isSyncing()).toBe(false);
  });

  it('removes Created and Duplicate bills and keeps Rejected ones flagged', () => {
    const { outcome, flush } = runSync();
    flush({
      results: [
        { id: '1', billNumber: 'PAT01-261220-D1-0001', status: 'Created' },
        { id: '2', billNumber: 'PAT01-261220-D1-0002', status: 'Duplicate' },
        {
          id: '3',
          billNumber: 'PAT01-261220-D1-0003',
          status: 'Rejected',
          message: 'Bill number already used',
        },
      ],
    });

    expect(queue.items().map((q) => q.bill.id)).toEqual(['3']);
    expect(queue.rejected()[0].message).toBe('Bill number already used');
    expect(sync.pendingCount()).toBe(0);
    expect(outcome()).toEqual({ sent: 3, accepted: 2, rejected: 1, failed: false });
    expect(sync.lastSyncAt()).not.toBeNull();
  });

  it('keeps every bill when the network fails, so they are retried later', () => {
    let outcome: SyncOutcome | undefined;
    sync.syncNow().subscribe((o) => (outcome = o));
    http.expectOne('/api/sync/bills').error(new ProgressEvent('error'), { status: 0 });

    expect(queue.pendingCount()).toBe(3);
    expect(queue.rejected()).toEqual([]);
    expect(outcome?.failed).toBe(true);
    expect(sync.lastError()).toContain('retried');
    expect(sync.isSyncing()).toBe(false);
  });

  it('keeps every bill on a server error', () => {
    let outcome: SyncOutcome | undefined;
    sync.syncNow().subscribe((o) => (outcome = o));
    http
      .expectOne('/api/sync/bills')
      .flush({ title: 'Server error' }, { status: 500, statusText: 'Server Error' });

    expect(queue.pendingCount()).toBe(3);
    expect(outcome?.failed).toBe(true);
  });

  it('does not re-send rejected bills', () => {
    queue.markRejected('2', 'Duplicate number');
    const { request, flush } = runSync();

    expect(request.bills.map((b) => b.id)).toEqual(['1', '3']);
    flush({ results: [] });
  });

  it('does not call the API when the outbox is empty', () => {
    queue.remove(['1', '2', '3']);
    let outcome: SyncOutcome | undefined;
    sync.syncNow().subscribe((o) => (outcome = o));

    http.expectNone('/api/sync/bills');
    expect(outcome).toEqual({ sent: 0, accepted: 0, rejected: 0, failed: false });
  });

  it('sends at most 200 bills per call', () => {
    for (let i = 4; i <= 250; i++) {
      queue.enqueue(makeBill(String(i)), 118);
    }
    const { request, flush } = runSync();

    expect(request.bills.length).toBe(200);
    flush({ results: [] });
  });
});
