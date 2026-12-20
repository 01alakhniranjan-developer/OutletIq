import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize, startWith } from 'rxjs';
import { DayCloseApi } from '@core/api/day-close.api';
import { DayCloseDto, DayClosePreviewDto } from '@core/models';
import { NotificationService } from '@core/notifications/notification.service';
import { OutletContextService } from '@core/outlet/outlet-context.service';
import { round2 } from '@core/utils/money.utils';
import { daysAgo, today } from '@core/utils/date.utils';
import { InrPipe } from '@shared/pipes/inr.pipe';

/**
 * End-of-day cash reconciliation: compare the cash the system expects with the
 * cash the manager counted in the drawer. Closing is final (the API answers 409 the second time).
 */
@Component({
  selector: 'app-day-close-page',
  imports: [ReactiveFormsModule, InrPipe, DatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './day-close-page.html',
})
export class DayClosePage {
  private readonly api = inject(DayCloseApi);
  private readonly notifications = inject(NotificationService);
  private readonly fb = inject(NonNullableFormBuilder);
  protected readonly outletContext = inject(OutletContextService);

  protected readonly pickForm = this.fb.group({
    outletId: [this.outletContext.selectedOutletId() ?? '', Validators.required],
    businessDate: [today(), Validators.required],
  });

  protected readonly closeForm = this.fb.group({
    countedCash: [0, [Validators.required, Validators.min(0)]],
    notes: ['', Validators.maxLength(500)],
  });

  protected readonly preview = signal<DayClosePreviewDto | null>(null);
  protected readonly result = signal<DayCloseDto | null>(null);
  protected readonly history = signal<DayCloseDto[]>([]);
  protected readonly busy = signal(false);

  // toSignal turns the form's valueChanges stream into a signal, so a live
  // "difference" can be computed while the manager types the counted amount.
  private readonly countedCash = toSignal(
    this.closeForm.controls.countedCash.valueChanges.pipe(
      startWith(this.closeForm.controls.countedCash.value),
    ),
    { requireSync: true },
  );
  protected readonly liveDifference = computed(() => {
    const preview = this.preview();
    return preview ? round2((this.countedCash() ?? 0) - preview.expectedCash) : 0;
  });

  constructor() {
    this.loadPreview();
  }

  protected loadPreview(): void {
    const { outletId, businessDate } = this.pickForm.getRawValue();
    if (!outletId) {
      return;
    }
    this.result.set(null);
    this.busy.set(true);
    this.api
      .preview(outletId, businessDate)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (preview) => {
          this.preview.set(preview);
          this.closeForm.reset({ countedCash: preview.expectedCash, notes: '' });
        },
        error: () => this.preview.set(null),
      });
    this.loadHistory(outletId);
  }

  protected submit(): void {
    const preview = this.preview();
    if (!preview || this.closeForm.invalid) {
      this.closeForm.markAllAsTouched();
      return;
    }
    const { countedCash, notes } = this.closeForm.getRawValue();
    this.busy.set(true);
    this.api
      .close({
        outletId: preview.outletId,
        businessDate: preview.businessDate,
        countedCash,
        notes: notes || undefined,
      })
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (result) => {
          this.result.set(result);
          this.preview.set({ ...preview, isClosed: true });
          this.notifications.success(
            'Day closed',
            `${result.outletCode} · ${result.businessDate} · ${result.status}`,
          );
          this.loadHistory(preview.outletId);
        },
        error: () => undefined,
      });
  }

  private loadHistory(outletId: string): void {
    this.api.history(outletId, daysAgo(30), today()).subscribe({
      next: (rows) => this.history.set(rows),
      error: () => this.history.set([]),
    });
  }
}
