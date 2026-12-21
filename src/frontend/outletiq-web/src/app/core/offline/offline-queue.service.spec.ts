import { TestBed } from '@angular/core/testing';
import { makeBill } from '../testing/test-data';
import { OfflineQueueService } from './offline-queue.service';

describe('OfflineQueueService', () => {
  let queue: OfflineQueueService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({});
    queue = TestBed.inject(OfflineQueueService);
  });

  it('starts empty', () => {
    expect(queue.items()).toEqual([]);
    expect(queue.pendingCount()).toBe(0);
  });

  it('enqueues bills as Pending and persists them to localStorage', () => {
    queue.enqueue(makeBill('1'), 118);

    expect(queue.pendingCount()).toBe(1);
    const stored = JSON.parse(localStorage.getItem('outletiq.outbox') ?? '[]');
    expect(stored[0].bill.id).toBe('1');
    expect(stored[0].state).toBe('Pending');
  });

  it('ignores the same bill id twice (double click on Save)', () => {
    queue.enqueue(makeBill('1'), 118);
    queue.enqueue(makeBill('1'), 118);
    expect(queue.items().length).toBe(1);
  });

  it('restores the outbox after a reload', () => {
    queue.enqueue(makeBill('1'), 118);
    queue.enqueue(makeBill('2'), 236);

    const reopened = new OfflineQueueService();
    expect(reopened.pending().map((q) => q.bill.id)).toEqual(['1', '2']);
  });

  it('removes accepted bills by id', () => {
    queue.enqueue(makeBill('1'), 118);
    queue.enqueue(makeBill('2'), 236);

    queue.remove(['1']);
    expect(queue.items().map((q) => q.bill.id)).toEqual(['2']);
  });

  it('marks a bill as rejected with the server message and stops counting it as pending', () => {
    queue.enqueue(makeBill('1'), 118);
    queue.markRejected('1', 'Bill number already used');

    expect(queue.pendingCount()).toBe(0);
    expect(queue.rejected()).toEqual([
      expect.objectContaining({ state: 'Rejected', message: 'Bill number already used' }),
    ]);
  });

  it('discards a rejected bill', () => {
    queue.enqueue(makeBill('1'), 118);
    queue.markRejected('1');
    queue.discard('1');
    expect(queue.items()).toEqual([]);
  });

  it('falls back to an empty outbox when storage is corrupted', () => {
    localStorage.setItem('outletiq.outbox', '{not json');
    expect(new OfflineQueueService().items()).toEqual([]);
  });
});
