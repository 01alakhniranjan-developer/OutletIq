import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  provideRouter,
  Router,
  RouterStateSnapshot,
  UrlTree,
} from '@angular/router';
import { Role } from '../models';
import { NotificationService } from '../notifications/notification.service';
import { AuthService } from './auth.service';
import { authGuard } from './auth.guard';
import { roleGuard } from './role.guard';

describe('route guards', () => {
  let currentRole: Role | null;
  let loggedIn: boolean;
  const notify = { error: vi.fn() };

  beforeEach(() => {
    currentRole = 'Cashier';
    loggedIn = true;
    notify.error.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: NotificationService, useValue: notify },
        {
          provide: AuthService,
          useValue: {
            hasRole: (...roles: Role[]) => currentRole !== null && roles.includes(currentRole),
            isLoggedIn: () => loggedIn,
            isTokenExpired: () => !loggedIn,
          },
        },
      ],
    });
  });

  const routeWithRoles = (roles?: Role[]): ActivatedRouteSnapshot =>
    ({ data: roles ? { roles } : {} }) as unknown as ActivatedRouteSnapshot;
  const state = { url: '/audit' } as RouterStateSnapshot;

  const runRoleGuard = (roles?: Role[]) =>
    TestBed.runInInjectionContext(() => roleGuard(routeWithRoles(roles), state));
  const serialize = (tree: unknown) => TestBed.inject(Router).serializeUrl(tree as UrlTree);

  describe('roleGuard', () => {
    it('allows routes without a roles list', () => {
      expect(runRoleGuard()).toBe(true);
    });

    it('allows a user whose role is listed', () => {
      currentRole = 'AreaManager';
      expect(runRoleGuard(['AreaManager', 'Admin'])).toBe(true);
    });

    it('redirects a user whose role is not listed to the home page and shows a message', () => {
      currentRole = 'Cashier';
      const result = runRoleGuard(['AreaManager', 'Admin']);

      expect(result).toBeInstanceOf(UrlTree);
      expect(serialize(result)).toBe('/');
      expect(notify.error).toHaveBeenCalled();
    });
  });

  describe('authGuard', () => {
    it('allows a signed-in user', () => {
      expect(TestBed.runInInjectionContext(() => authGuard(routeWithRoles(), state))).toBe(true);
    });

    it('sends an anonymous user to /login with the return url', () => {
      loggedIn = false;
      const result = TestBed.runInInjectionContext(() => authGuard(routeWithRoles(), state));
      expect(serialize(result)).toBe('/login?returnUrl=%2Faudit');
    });
  });
});
