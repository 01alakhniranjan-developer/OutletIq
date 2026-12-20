import { HttpErrorResponse } from '@angular/common/http';
import { describeHttpError } from './error.interceptor';

describe('describeHttpError', () => {
  it('uses ProblemDetails title and detail', () => {
    const error = new HttpErrorResponse({
      status: 409,
      error: { title: 'Day already closed', status: 409, detail: 'PAT01 2026-12-20 is closed.' },
    });
    expect(describeHttpError(error)).toEqual({
      title: 'Day already closed',
      detail: 'PAT01 2026-12-20 is closed.',
    });
  });

  it('flattens validation errors when there is no detail', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'Validation failed',
        status: 400,
        errors: { Reason: ['Reason is required.'], Qty: ['Too low.'] },
      },
    });
    expect(describeHttpError(error)).toEqual({
      title: 'Validation failed',
      detail: 'Reason is required. Too low.',
    });
  });

  it('explains network errors', () => {
    expect(describeHttpError(new HttpErrorResponse({ status: 0 })).title).toBe('Network error');
  });

  it('falls back to a generic message by status code', () => {
    expect(describeHttpError(new HttpErrorResponse({ status: 429 })).title).toContain(
      'Too many requests',
    );
  });
});
