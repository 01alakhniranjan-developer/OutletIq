import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

/**
 * Adds `Authorization: Bearer <token>` to every API call and handles 401.
 *
 * Only relative `/api` URLs get the token, so it can never leak to a third-party host.
 * A 401 means the token is missing, expired or revoked: we drop the session and go to
 * /login. The login call itself is excluded, because there a 401 just means
 * "wrong password" and the login form shows that message.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const isApiCall = req.url.startsWith('/api/');
  const isLoginCall = req.url === '/api/auth/login';
  const token = auth.token();

  const request =
    isApiCall && !isLoginCall && token
      ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : req;

  return next(request).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401 && isApiCall && !isLoginCall) {
        auth.logout(router.url);
      }
      return throwError(() => error);
    }),
  );
};
