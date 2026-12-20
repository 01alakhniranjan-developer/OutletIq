import { DestroyRef, inject, Injectable, signal } from '@angular/core';

/**
 * Online/offline status as a signal.
 *
 * navigator.onLine only tells us whether the device has *a* network, not whether the
 * API is reachable, so the sync service still treats any failed call as "try later".
 * It is good enough to show the badge and to trigger a sync when the network returns.
 */
@Injectable({ providedIn: 'root' })
export class NetworkStatusService {
  private readonly _online = signal(typeof navigator === 'undefined' ? true : navigator.onLine);
  readonly online = this._online.asReadonly();

  constructor() {
    const setOnline = (): void => this._online.set(true);
    const setOffline = (): void => this._online.set(false);
    window.addEventListener('online', setOnline);
    window.addEventListener('offline', setOffline);

    inject(DestroyRef).onDestroy(() => {
      window.removeEventListener('online', setOnline);
      window.removeEventListener('offline', setOffline);
    });
  }
}
