import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuditApi } from '@core/api/audit.api';
import { AuditLogDto, PagedResult } from '@core/models';
import { daysAgo, today } from '@core/utils/date.utils';
import { Pager } from '@shared/pager/pager';

const PAGE_SIZE = 25;

/** Who changed what and when (AreaManager, Admin). Read-only and paged on the server. */
@Component({
  selector: 'app-audit-page',
  imports: [ReactiveFormsModule, DatePipe, Pager],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header"><h1>Audit log</h1></div>

    <form class="card form-grid" [formGroup]="filterForm" (ngSubmit)="load(1)">
      <div class="field">
        <label for="entity">Entity</label>
        <select id="entity" class="input" formControlName="entityName">
          <option value="">All</option>
          @for (entity of entities; track entity) {
            <option [value]="entity">{{ entity }}</option>
          }
        </select>
      </div>
      <div class="field">
        <label for="from">From</label>
        <input id="from" class="input" type="date" formControlName="from" />
      </div>
      <div class="field">
        <label for="to">To</label>
        <input id="to" class="input" type="date" formControlName="to" />
      </div>
      <button type="submit" class="btn" [disabled]="loading()">Search</button>
    </form>

    <section class="card mt table-wrap">
      <table class="table">
        <thead>
          <tr>
            <th>When</th>
            <th>User</th>
            <th>Entity</th>
            <th>Action</th>
            <th>Details</th>
          </tr>
        </thead>
        <tbody>
          @for (entry of result()?.items ?? []; track entry.id) {
            <tr>
              <td>{{ entry.timestamp | date: 'dd MMM yyyy, HH:mm:ss' }}</td>
              <td>{{ entry.userName }}</td>
              <td>
                {{ entry.entityName }} <small class="muted">{{ entry.entityId.slice(0, 8) }}</small>
              </td>
              <td>
                <span class="badge badge--neutral">{{ entry.action }}</span>
              </td>
              <td class="muted">{{ entry.details }}</td>
            </tr>
          } @empty {
            <tr>
              <td colspan="5" class="empty">{{ loading() ? 'Loading…' : 'No audit entries.' }}</td>
            </tr>
          }
        </tbody>
      </table>
      @if (result(); as r) {
        <app-pager
          [page]="r.page"
          [pageSize]="r.pageSize"
          [totalCount]="r.totalCount"
          (pageChange)="load($event)"
        />
      }
    </section>
  `,
})
export class AuditPage {
  private readonly api = inject(AuditApi);

  /** Entities the API writes audit entries for (free text on the server; this list is for convenience). */
  protected readonly entities = [
    'Bill',
    'DayClose',
    'Stock',
    'OutletPrice',
    'Item',
    'Category',
    'Outlet',
    'User',
  ];

  protected readonly filterForm = inject(NonNullableFormBuilder).group({
    entityName: '',
    from: daysAgo(30),
    to: today(),
  });

  protected readonly result = signal<PagedResult<AuditLogDto> | null>(null);
  protected readonly loading = signal(false);

  constructor() {
    this.load(1);
  }

  protected load(page: number): void {
    const { entityName, from, to } = this.filterForm.getRawValue();
    this.loading.set(true);
    this.api
      .search({ entityName: entityName || undefined, from, to, page, pageSize: PAGE_SIZE })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({ next: (result) => this.result.set(result), error: () => undefined });
  }
}
