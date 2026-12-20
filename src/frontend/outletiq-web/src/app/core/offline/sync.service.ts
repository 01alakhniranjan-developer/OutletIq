import { HttpClient, HttpContext } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import {
  catchError,
  EMPTY,
  exhaustMap,
  filter,
  finalize,
  fromEvent,
  map,
  merge,
  Observable,
  of,
  tap,
  timer,
} from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { SKIP_ERROR_TOAST } from '../http/error.interceptor';
import { SyncBillsRequest, SyncBillsResponse } from '../models';
import { DeviceService } from './device.service';
import { NetworkStatusService } from './network-status.service';
import { OfflineQueueService } from './offline-queue.service';

/** API limit for one sync call. */
export const SYNC_BATCH_SIZE = 200;
export const AUTO_SYNC_INTERVAL_MS = 30_000;

export interface SyncOutcome {
  sent: number;
  accepted: number;
  rejected: number;
  /** True when the call failed (offline, server down); nothing was removed. */
  failed: boolean;
}

/**
 * Pushes the local outbox to POST /api/sync/bills.
 *
 * Why this is safe to retry at any time: every bill carries a client-generated UUID,
 * and the server answers `Duplicate` for an id it already has. So if the response is
 * lost after the server saved the bills, the next sync just gets "Duplicate" and we
 * remove them then. This is idempotency, and it is what makes offline-first work.
 */
@Injectable({ providedIn: 'root' })
export class SyncService {
  private readonly http = inject(HttpClient);
  private readonly queue = inject(OfflineQueueService);
  private readonly device = inject(DeviceService);
  private readonly network = inject(NetworkStatusService);
  private readonly auth = inject(AuthService);

  private readonly _isSyncing = signal(false);
  private readonly _lastSyncAt = signal<string | null>(null);
  private readonly _lastError = signal<string | null>(null);

  readonly isSyncing = this._isSyncing.asReadonly();
  readonly lastSyncAt = this._lastSyncAt.asReadonly();
  readonly lastError = this._lastError.asReadonly();
  readonly pendingCount = this.queue.pendingCount;
  readonly rejectedCount = computed(() => this.queue.rejected().length);

  /**
   * Sends one batch of pending bills. Never throws: a network error is reported in
   * the outcome and the bills simply stay in the outbox for the next attempt.
   */
  syncNow(): Observable<SyncOutcome> {
    const batch = this.queue.pending().slice(0, SYNC_BATCH_SIZE);
    if (batch.length === 0) {
      return of({ sent: 0, accepted: 0, rejected: 0, failed: false });
    }

    const request: SyncBillsRequest = {
      deviceId: this.device.deviceId,
      bills: batch.map((q) => q.bill),
    };
    this._isSyncing.set(true);

    return this.http
      .post<SyncBillsResponse>('/api/sync/bills', request, {
        // Background sync must not spam toasts every 30 seconds while offline.
        context: new HttpContext().set(SKIP_ERROR_TOAST, true),
      })
      .pipe(
        map((response) => this.applyResults(response, batch.length)),
        tap(() => {
          this._lastSyncAt.set(new Date().toISOString());
          this._lastError.set(null);
        }),
        catchError(() => {
          this._lastError.set('Sync failed. Bills are kept on this device and will be retried.');
          return of<SyncOutcome>({ sent: batch.length, accepted: 0, rejected: 0, failed: true });
        }),
        finalize(() => this._isSyncing.set(false)),
      );
  }

  /**
   * Triggers: immediately (app start), every 30 s, and when the browser comes back online.
   * exhaustMap ignores new triggers while a sync is running, so calls never overlap.
   * Subscribe from a component that lives only while the user is signed in (the shell).
   */
  autoSync(intervalMs = AUTO_SYNC_INTERVAL_MS): Observable<SyncOutcome> {
    return merge(timer(0, intervalMs), fromEvent(window, 'online')).pipe(
      filter(
        () => this.network.online() && this.auth.isLoggedIn() && this.queue.pendingCount() > 0,
      ),
      exhaustMap(() => this.syncNow().pipe(catchError(() => EMPTY))),
    );
  }

  private applyResults(response: SyncBillsResponse, sent: number): SyncOutcome {
    const acceptedIds: string[] = [];
    let rejected = 0;

    for (const result of response.results) {
      if (result.status === 'Created' || result.status === 'Duplicate') {
        acceptedIds.push(result.id);
      } else {
        rejected++;
        this.queue.markRejected(result.id, result.message);
      }
    }
    this.queue.remove(acceptedIds);
    // Bills the server did not mention stay Pending and are retried next time.
    return { sent, accepted: acceptedIds.length, rejected, failed: false };
  }
}
