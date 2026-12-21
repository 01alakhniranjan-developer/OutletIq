import {
  afterRenderEffect,
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  input,
  viewChild,
} from '@angular/core';
import { Chart, ChartDataset, registerables } from 'chart.js';

// Register controllers, scales and plugins once. Only the lazy chunks that use
// ChartComponent (dashboard, AI) pull chart.js in, so the POS stays light.
Chart.register(...registerables);

/** Brand palette shared by all charts; datasets without a colour take the next one. */
export const CHART_COLORS = ['#2563eb', '#f59e0b', '#10b981', '#ef4444', '#8b5cf6', '#06b6d4'];

export type SimpleChartType = 'bar' | 'line' | 'doughnut';

/**
 * Thin wrapper around chart.js.
 *
 * Inputs are signals; afterRenderEffect re-runs whenever one of them changes and
 * redraws the chart. afterRenderEffect (not effect) is used because it runs after
 * Angular has rendered the DOM, so the <canvas> is guaranteed to exist.
 */
@Component({
  selector: 'app-chart',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="chart-box" [style.height.px]="height()"><canvas #canvas></canvas></div>`,
  styles: `
    .chart-box {
      position: relative;
      width: 100%;
    }
  `,
})
export class ChartComponent {
  readonly type = input<SimpleChartType>('bar');
  readonly labels = input.required<string[]>();
  readonly datasets = input.required<ChartDataset[]>();
  readonly height = input(280);
  /** Format y-axis ticks and tooltips as rupees. */
  readonly currency = input(false);

  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
  private chart?: Chart;

  constructor() {
    afterRenderEffect(() => {
      // Reading the signals here makes them dependencies of the effect.
      this.draw(this.type(), this.labels(), this.datasets(), this.currency());
    });
    inject(DestroyRef).onDestroy(() => this.chart?.destroy());
  }

  private draw(
    type: SimpleChartType,
    labels: string[],
    datasets: ChartDataset[],
    currency: boolean,
  ): void {
    // Re-creating is simpler than diffing and cheap for the small charts we draw.
    this.chart?.destroy();

    const coloured = datasets.map((dataset, index) => {
      const color = type === 'doughnut' ? CHART_COLORS : CHART_COLORS[index % CHART_COLORS.length];
      return { backgroundColor: color, borderColor: color, ...dataset } as ChartDataset;
    });

    const money = new Intl.NumberFormat('en-IN', {
      style: 'currency',
      currency: 'INR',
      maximumFractionDigits: 0,
    });
    const formatValue = (value: number | string): string =>
      currency ? money.format(Number(value)) : String(value);

    this.chart = new Chart(this.canvas().nativeElement, {
      type,
      data: { labels, datasets: coloured },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          legend: { display: datasets.length > 1 || type === 'doughnut', position: 'bottom' },
          tooltip: {
            callbacks: {
              label: (ctx) =>
                `${ctx.dataset.label ?? ctx.label}: ${formatValue(ctx.raw as number)}`,
            },
          },
        },
        scales:
          type === 'doughnut'
            ? {}
            : { y: { beginAtZero: true, ticks: { callback: (value) => formatValue(value) } } },
      },
    });
  }
}
