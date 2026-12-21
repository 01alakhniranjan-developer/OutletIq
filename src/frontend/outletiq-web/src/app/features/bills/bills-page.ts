import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { catchError, EMPTY, finalize, Subject, switchMap } from 'rxjs';
import { BillsApi } from '@core/api/bills.api';
import { AuthService } from '@core/auth/auth.service';
import {
  BillDetailDto,
  BillQuery,
  BillStatus,
  BillSummaryDto,
  MANAGER_ROLES,
  PagedResult,
} from '@core/models';
import { NotificationService } from '@core/notifications/notification.service';
import { OutletContextService } from '@core/outlet/outlet-context.service';
import { daysAgo, today } from '@core/utils/date.utils';
import { Pager } from '@shared/pager/pager';
import { InrPipe } from '@shared/pipes/inr.pipe';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-bills-page',
  imports: [ReactiveFormsModule, DatePipe, InrPipe, Pager],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './bills-page.html',
})
export class BillsPage {
  private readonly billsApi = inject(BillsApi);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);
  protected readonly outletContext = inject(OutletContextService);

  protected readonly canVoid = this.auth.hasRole(...MANAGER_ROLES);
  protected readonly statuses: BillStatus[] = ['Completed', 'Voided'];

  protected readonly filterForm = inject(NonNullableFormBuilder).group({
    outletId: '',
    from: daysAgo(6),
    to: today(),
    status: '' as BillStatus | '',
  });

  protected readonly page = signal(1);
  protected readonly result = signal<PagedResult<BillSummaryDto> | null>(null);
  protected readonly loading = signal(false);
  protected readonly selected = signal<BillDetailDto | null>(null);
  protected readonly voiding = signal(false);

  /** Each emission is a search; switchMap drops the answer of an older, slower search. */
  private readonly search$ = new Subject<BillQuery>();

  constructor() {
    this.search$
      .pipe(
        switchMap((query) => {
          this.loading.set(true);
          return this.billsApi.search(query).pipe(
            finalize(() => this.loading.set(false)),
            catchError(() => EMPTY),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.result.set(result));

    this.search(1);
  }

  protected search(page: number): void {
    const { outletId, from, to, status } = this.filterForm.getRawValue();
    this.page.set(page);
    this.search$.next({
      outletId: outletId || undefined,
      from: from || undefined,
      to: to || undefined,
      status: status || undefined,
      page,
      pageSize: PAGE_SIZE,
    });
  }

  protected open(bill: BillSummaryDto): void {
    this.billsApi
      .get(bill.id)
      .subscribe({ next: (detail) => this.selected.set(detail), error: () => undefined });
  }

  protected close(): void {
    this.selected.set(null);
  }

  protected voidBill(bill: BillDetailDto): void {
    const reason = prompt(`Reason for voiding ${bill.billNumber}:`)?.trim();
    if (!reason) {
      return;
    }
    this.voiding.set(true);
    this.billsApi
      .void(bill.id, reason)
      .pipe(finalize(() => this.voiding.set(false)))
      .subscribe({
        next: (updated) => {
          this.selected.set(updated);
          this.notifications.success('Bill voided', updated.billNumber);
          this.search(this.page());
        },
        error: () => undefined,
      });
  }
}
