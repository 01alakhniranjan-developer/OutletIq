import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ChartDataset } from 'chart.js';
import { finalize, forkJoin } from 'rxjs';
import { ReportsApi } from '@core/api/reports.api';
import {
  ReportFilter,
  SalesSummaryDto,
  TopItemDto,
  TopOutletDto,
  WeeklyComparisonDto,
} from '@core/models';
import { OutletContextService } from '@core/outlet/outlet-context.service';
import { daysAgo, today } from '@core/utils/date.utils';
import { ChartComponent } from '@shared/chart/chart';
import { InrPipe } from '@shared/pipes/inr.pipe';

interface DashboardData {
  summary: SalesSummaryDto;
  topOutlets: TopOutletDto[];
  topItems: TopItemDto[];
  weekly: WeeklyComparisonDto;
}

/**
 * Head-office dashboard. The four report calls are independent, so forkJoin runs
 * them in parallel and renders once all have answered (one loading state, not four).
 */
@Component({
  selector: 'app-dashboard-page',
  imports: [ReactiveFormsModule, ChartComponent, InrPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dashboard-page.html',
})
export class DashboardPage {
  private readonly reports = inject(ReportsApi);
  protected readonly outletContext = inject(OutletContextService);

  protected readonly filterForm = inject(NonNullableFormBuilder).group({
    from: daysAgo(6),
    to: today(),
    outletId: '',
  });

  protected readonly loading = signal(false);
  protected readonly data = signal<DashboardData | null>(null);

  // Chart inputs are derived with computed(), so the charts redraw only when the data changes.
  protected readonly paymentChart = computed(() => {
    const modes = this.data()?.summary.byPaymentMode ?? [];
    return {
      labels: modes.map((m) => (m.paymentMode === 'Upi' ? 'UPI' : m.paymentMode)),
      datasets: [{ label: 'Sales', data: modes.map((m) => m.amount) }] as ChartDataset[],
    };
  });

  protected readonly topItemsChart = computed(() => {
    const items = this.data()?.topItems ?? [];
    return {
      labels: items.map((i) => i.itemName),
      datasets: [{ label: 'Sales', data: items.map((i) => i.totalSales) }] as ChartDataset[],
    };
  });

  protected readonly weeklyChart = computed(() => {
    const days = this.data()?.weekly.days ?? [];
    return {
      labels: days.map((d) => d.dayName),
      datasets: [
        { label: 'This week', data: days.map((d) => d.thisWeek), tension: 0.3 },
        { label: 'Last week', data: days.map((d) => d.lastWeek), tension: 0.3, borderDash: [6, 4] },
      ] as ChartDataset[],
    };
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    const { from, to, outletId } = this.filterForm.getRawValue();
    const filter: ReportFilter = { from, to, outletId: outletId || undefined };

    this.loading.set(true);
    forkJoin({
      summary: this.reports.salesSummary(filter),
      topOutlets: this.reports.topOutlets(filter),
      topItems: this.reports.topItems(filter),
      weekly: this.reports.weeklyComparison(filter.outletId),
    })
      .pipe(finalize(() => this.loading.set(false)))
      // Errors are already shown as a toast by errorInterceptor.
      .subscribe({ next: (data) => this.data.set(data), error: () => undefined });
  }
}
