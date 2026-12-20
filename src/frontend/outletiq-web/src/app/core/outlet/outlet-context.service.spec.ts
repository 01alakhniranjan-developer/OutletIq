import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AuthService } from '../auth/auth.service';
import { CurrentUser } from '../models';
import { makeUser } from '../testing/test-data';
import { OutletContextService } from './outlet-context.service';

describe('OutletContextService', () => {
  const user = signal<CurrentUser | null>(null);

  beforeEach(() => {
    localStorage.clear();
    user.set(
      makeUser({
        role: 'AreaManager',
        outlets: [
          { id: 'o1', code: 'PAT01', name: 'Patna 1' },
          { id: 'o2', code: 'PAT02', name: 'Patna 2' },
        ],
      }),
    );
    TestBed.configureTestingModule({
      providers: [{ provide: AuthService, useValue: { currentUser: user } }],
    });
  });

  it("defaults to the user's first outlet", () => {
    const context = TestBed.inject(OutletContextService);
    expect(context.selectedOutlet()?.code).toBe('PAT01');
    expect(context.hasManyOutlets()).toBe(true);
  });

  it('switches outlet and keeps the choice while it is still allowed', () => {
    const context = TestBed.inject(OutletContextService);
    context.select('o2');
    expect(context.selectedOutlet()?.code).toBe('PAT02');

    // A new outlet list that still contains o2 keeps the selection.
    user.set(makeUser({ outlets: [{ id: 'o2', code: 'PAT02', name: 'Patna 2' }] }));
    expect(context.selectedOutletId()).toBe('o2');
  });

  it('falls back to the first outlet when the selected one is no longer allowed', () => {
    const context = TestBed.inject(OutletContextService);
    context.select('o2');

    user.set(makeUser({ outlets: [{ id: 'o3', code: 'GAY01', name: 'Gaya' }] }));
    expect(context.selectedOutlet()?.code).toBe('GAY01');
  });
});
