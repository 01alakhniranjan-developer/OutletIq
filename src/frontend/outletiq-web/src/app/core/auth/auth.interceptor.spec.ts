import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpTesting: HttpTestingController;
  const token = signal<string | null>('jwt-token');
  const logout = vi.fn();

  beforeEach(() => {
    token.set('jwt-token');
    logout.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
        // A fake AuthService keeps the test focused on the interceptor only.
        { provide: AuthService, useValue: { token, logout } },
      ],
    });
    http = TestBed.inject(HttpClient);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpTesting.verify());

  it('adds the Bearer token to API calls', () => {
    http.get('/api/bills').subscribe();
    const req = httpTesting.expectOne('/api/bills');
    expect(req.request.headers.get('Authorization')).toBe('Bearer jwt-token');
    req.flush([]);
  });

  it('does not add a header when there is no token', () => {
    token.set(null);
    http.get('/api/bills').subscribe();
    const req = httpTesting.expectOne('/api/bills');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush([]);
  });

  it('never sends the token to other hosts or to the login call', () => {
    http.get('https://example.com/api/data').subscribe();
    http.post('/api/auth/login', {}).subscribe();

    expect(
      httpTesting.expectOne('https://example.com/api/data').request.headers.has('Authorization'),
    ).toBe(false);
    expect(httpTesting.expectOne('/api/auth/login').request.headers.has('Authorization')).toBe(
      false,
    );
  });

  it('logs out on 401 and still passes the error on', () => {
    let failed = false;
    http.get('/api/bills').subscribe({ error: () => (failed = true) });
    httpTesting.expectOne('/api/bills').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(logout).toHaveBeenCalledTimes(1);
    expect(failed).toBe(true);
  });

  it('does not log out when the login call itself returns 401 (wrong password)', () => {
    http.post('/api/auth/login', {}).subscribe({ error: () => undefined });
    httpTesting
      .expectOne('/api/auth/login')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(logout).not.toHaveBeenCalled();
  });

  it('does not log out on 403 (signed in, but not allowed)', () => {
    http.get('/api/audit').subscribe({ error: () => undefined });
    httpTesting.expectOne('/api/audit').flush(null, { status: 403, statusText: 'Forbidden' });

    expect(logout).not.toHaveBeenCalled();
  });
});
