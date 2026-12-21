import { HttpContextToken, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ProblemDetails } from '../models';
import { NotificationService } from '../notifications/notification.service';

/**
 * Set this token on a request to handle its errors yourself, e.g. background
 * sync and the catalog refresh, which fail quietly while the device is offline.
 *
 *   http.get(url, { context: new HttpContext().set(SKIP_ERROR_TOAST, true) })
 */
export const SKIP_ERROR_TOAST = new HttpContextToken<boolean>(() => false);

/** Turns an HTTP error into a short user-facing title and detail. */
export function describeHttpError(error: HttpErrorResponse): { title: string; detail?: string } {
  if (error.status === 0) {
    return {
      title: 'Network error',
      detail: 'The server could not be reached. Check your connection.',
    };
  }

  const problem = error.error as Partial<ProblemDetails> | null;
  if (problem && typeof problem === 'object' && problem.title) {
    // 400 validation errors carry a field -> messages map; flatten it into one line.
    const validation = problem.errors ? Object.values(problem.errors).flat().join(' ') : '';
    return { title: problem.title, detail: problem.detail ?? (validation || undefined) };
  }

  const fallback: Record<number, string> = {
    403: 'You are not allowed to do this.',
    404: 'Not found.',
    409: 'This conflicts with existing data.',
    429: 'Too many requests. Please wait a moment.',
  };
  return { title: fallback[error.status] ?? `Request failed (${error.status})` };
}

/**
 * Shows API errors (RFC 7807 ProblemDetails) as toasts so every page gets
 * consistent error feedback without its own try/catch. 401 is skipped because
 * the auth interceptor already redirects to the login page.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const notifications = inject(NotificationService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse &&
        error.status !== 401 &&
        !req.context.get(SKIP_ERROR_TOAST)
      ) {
        const { title, detail } = describeHttpError(error);
        notifications.error(title, detail);
      }
      return throwError(() => error);
    }),
  );
};
