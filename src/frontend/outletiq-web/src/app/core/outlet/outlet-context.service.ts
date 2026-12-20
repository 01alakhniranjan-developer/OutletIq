import { computed, effect, inject, Injectable, linkedSignal } from '@angular/core';
import { AuthService } from '../auth/auth.service';
import { OutletRef } from '../models';
import { storage } from '../utils/storage';

const SELECTED_OUTLET_KEY = 'selectedOutletId';

/**
 * Holds the outlet the user is working on (POS, stock, day close).
 *
 * linkedSignal is used because the selection *depends on* the user's outlets but can
 * also be changed by hand: when the outlet list changes (another user logs in) the
 * selection is re-derived, keeping the previous choice only if it is still allowed.
 */
@Injectable({ providedIn: 'root' })
export class OutletContextService {
  private readonly auth = inject(AuthService);

  readonly outlets = computed<OutletRef[]>(() => this.auth.currentUser()?.outlets ?? []);
  readonly hasManyOutlets = computed(() => this.outlets().length > 1);

  readonly selectedOutletId = linkedSignal<OutletRef[], string | null>({
    source: this.outlets,
    computation: (outlets, previous) => {
      const wanted = previous?.value ?? storage.get<string | null>(SELECTED_OUTLET_KEY, null);
      return outlets.find((o) => o.id === wanted)?.id ?? outlets[0]?.id ?? null;
    },
  });

  readonly selectedOutlet = computed<OutletRef | null>(
    () => this.outlets().find((o) => o.id === this.selectedOutletId()) ?? null,
  );

  constructor() {
    // Remember the choice across reloads.
    effect(() => {
      const id = this.selectedOutletId();
      if (id) {
        storage.set(SELECTED_OUTLET_KEY, id);
      }
    });
  }

  select(outletId: string): void {
    this.selectedOutletId.set(outletId);
  }
}
