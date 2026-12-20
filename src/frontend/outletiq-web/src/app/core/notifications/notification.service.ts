import { Injectable, signal } from '@angular/core';

export type ToastKind = 'success' | 'error' | 'info';

export interface Toast {
  id: number;
  kind: ToastKind;
  title: string;
  detail?: string;
}

/**
 * App-wide toast messages. The state is a signal, so the <app-toast-container>
 * re-renders automatically (no zone.js needed) whenever a toast is added or removed.
 */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  private nextId = 1;
  private readonly _toasts = signal<Toast[]>([]);
  readonly toasts = this._toasts.asReadonly();

  success(title: string, detail?: string): void {
    this.show('success', title, detail);
  }

  error(title: string, detail?: string): void {
    // Errors stay a little longer so the user has time to read them.
    this.show('error', title, detail, 7000);
  }

  info(title: string, detail?: string): void {
    this.show('info', title, detail);
  }

  dismiss(id: number): void {
    this._toasts.update((list) => list.filter((t) => t.id !== id));
  }

  private show(kind: ToastKind, title: string, detail?: string, durationMs = 4000): void {
    const toast: Toast = { id: this.nextId++, kind, title, detail };
    // Keep at most 4 on screen; an error storm should not cover the whole page.
    this._toasts.update((list) => [...list.slice(-3), toast]);
    setTimeout(() => this.dismiss(toast.id), durationMs);
  }
}
