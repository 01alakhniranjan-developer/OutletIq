import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { makeLoginResponse, makeUser } from '../testing/test-data';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let http: HttpTestingController;

  function setup(): AuthService {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    return TestBed.inject(AuthService);
  }

  beforeEach(() => localStorage.clear());
  afterEach(() => http.verify());

  it('is logged out by default', () => {
    const auth = setup();
    expect(auth.isLoggedIn()).toBe(false);
    expect(auth.currentUser()).toBeNull();
    expect(auth.token()).toBeNull();
  });

  it('login stores the token and user in signals and localStorage', () => {
    const auth = setup();
    const response = makeLoginResponse({ user: makeUser({ fullName: 'Asha Kumari' }) });

    auth.login({ userName: 'cashier.pat01', password: 'Cashier@123' }).subscribe();
    const req = http.expectOne('/api/auth/login');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ userName: 'cashier.pat01', password: 'Cashier@123' });
    req.flush(response);

    expect(auth.isLoggedIn()).toBe(true);
    expect(auth.token()).toBe('jwt-token');
    expect(auth.currentUser()?.fullName).toBe('Asha Kumari');
    expect(JSON.parse(localStorage.getItem('outletiq.session') ?? '{}').accessToken).toBe(
      'jwt-token',
    );
  });

  it('restores a valid session after a reload', () => {
    localStorage.setItem('outletiq.session', JSON.stringify(makeLoginResponse()));
    const auth = setup();
    expect(auth.isLoggedIn()).toBe(true);
    expect(auth.isTokenExpired()).toBe(false);
  });

  it('drops an expired session on start-up', () => {
    localStorage.setItem(
      'outletiq.session',
      JSON.stringify(makeLoginResponse({ expiresAt: new Date(Date.now() - 1000).toISOString() })),
    );
    const auth = setup();
    expect(auth.isLoggedIn()).toBe(false);
    expect(localStorage.getItem('outletiq.session')).toBeNull();
  });

  it('isTokenExpired compares expiresAt with the given time', () => {
    localStorage.setItem(
      'outletiq.session',
      JSON.stringify(makeLoginResponse({ expiresAt: '2099-01-01T00:00:00Z' })),
    );
    const auth = setup();
    expect(auth.isTokenExpired(Date.parse('2098-12-31T23:59:59Z'))).toBe(false);
    expect(auth.isTokenExpired(Date.parse('2099-01-01T00:00:00Z'))).toBe(true);
  });

  it('hasRole matches any of the given roles', () => {
    localStorage.setItem(
      'outletiq.session',
      JSON.stringify(makeLoginResponse({ user: makeUser({ role: 'OutletManager' }) })),
    );
    const auth = setup();

    expect(auth.hasRole('OutletManager')).toBe(true);
    expect(auth.hasRole('Cashier', 'OutletManager')).toBe(true);
    expect(auth.hasRole('Admin')).toBe(false);
    expect(auth.hasRole()).toBe(false);
  });

  it('logout clears the session and navigates to /login', () => {
    localStorage.setItem('outletiq.session', JSON.stringify(makeLoginResponse()));
    const auth = setup();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    auth.logout('/bills');

    expect(auth.isLoggedIn()).toBe(false);
    expect(auth.hasRole('Cashier')).toBe(false);
    expect(localStorage.getItem('outletiq.session')).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { returnUrl: '/bills' } });
  });
});
