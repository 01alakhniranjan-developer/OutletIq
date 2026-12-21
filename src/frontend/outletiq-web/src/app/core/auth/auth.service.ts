import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, map, tap } from 'rxjs';
import { CurrentUser, LoginRequest, LoginResponse, Role } from '../models';
import { storage } from '../utils/storage';

interface StoredSession {
  accessToken: string;
  expiresAt: string;
  user: CurrentUser;
}

const SESSION_KEY = 'session';

/**
 * Owns the signed-in session: JWT, its expiry and the current user.
 *
 * The session is kept in localStorage so a page refresh (or reopening the POS
 * while offline) does not force a new login. State is exposed as signals so
 * templates and computed() values react to login/logout without manual subscriptions.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly session = signal<StoredSession | null>(
    storage.get<StoredSession | null>(SESSION_KEY, null),
  );
  private expiryTimer?: ReturnType<typeof setTimeout>;

  readonly currentUser = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.accessToken ?? null);
  readonly role = computed(() => this.currentUser()?.role ?? null);
  /** True while a session exists. Expiry is checked separately by isTokenExpired(). */
  readonly isLoggedIn = computed(() => this.session() !== null);

  constructor() {
    // A stale session from yesterday must not look logged in after a refresh.
    if (this.isTokenExpired()) {
      this.clearSession();
    } else {
      this.scheduleExpiry();
    }
  }

  login(request: LoginRequest): Observable<CurrentUser> {
    return this.http.post<LoginResponse>('/api/auth/login', request).pipe(
      tap((response) => {
        const session: StoredSession = {
          accessToken: response.accessToken,
          expiresAt: response.expiresAt,
          user: response.user,
        };
        storage.set(SESSION_KEY, session);
        this.session.set(session);
        this.scheduleExpiry();
      }),
      map((response) => response.user),
    );
  }

  /** Clears the session and sends the user to the login page. */
  logout(returnUrl?: string): void {
    this.clearSession();
    void this.router.navigate(['/login'], {
      queryParams: returnUrl && returnUrl !== '/login' ? { returnUrl } : {},
    });
  }

  /** True when the user has any of the given roles. */
  hasRole(...roles: Role[]): boolean {
    const role = this.role();
    return role !== null && roles.includes(role);
  }

  isTokenExpired(now: number = Date.now()): boolean {
    const session = this.session();
    if (!session) {
      return true;
    }
    const expiresAt = Date.parse(session.expiresAt);
    // An unparsable date is treated as expired: safer than trusting it forever.
    return Number.isNaN(expiresAt) || expiresAt <= now;
  }

  private clearSession(): void {
    clearTimeout(this.expiryTimer);
    storage.remove(SESSION_KEY);
    this.session.set(null);
  }

  /** Logs the user out automatically when the token expires while the app is open. */
  private scheduleExpiry(): void {
    clearTimeout(this.expiryTimer);
    const session = this.session();
    if (!session) {
      return;
    }
    const msLeft = Date.parse(session.expiresAt) - Date.now();
    // setTimeout overflows above ~24.8 days; tokens are short-lived so we just cap it.
    if (msLeft > 0 && msLeft < 2_147_483_647) {
      this.expiryTimer = setTimeout(() => this.logout(this.router.url), msLeft);
    }
  }
}
