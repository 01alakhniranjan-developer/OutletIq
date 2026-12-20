import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ChartDataset } from 'chart.js';
import { finalize } from 'rxjs';
import { AiApi } from '@core/api/ai.api';
import { AiAnswerDto } from '@core/models';
import { ChartComponent } from '@shared/chart/chart';

/**
 * Natural-language questions over sales data (NL -> SQL on the server).
 * The page shows the answer, an optional chart, the raw rows and the generated SQL,
 * so a user can always check how the answer was produced.
 */
@Component({
  selector: 'app-ai-page',
  imports: [ReactiveFormsModule, ChartComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './ai-page.html',
})
export class AiPage {
  private readonly aiApi = inject(AiApi);

  protected readonly examples = [
    'Top 5 items this week',
    'Sales by payment mode today',
    'Which outlets sold the most in the last 7 days',
    'Daily sales for the last 7 days',
    'Which items are low on stock',
  ];

  protected readonly form = inject(NonNullableFormBuilder).group({
    question: ['', [Validators.required, Validators.maxLength(500)]],
  });
  protected readonly asking = signal(false);
  protected readonly answer = signal<AiAnswerDto | null>(null);

  /** Builds chart inputs from the `chart` hint: which column is the label and which the value. */
  protected readonly chart = computed(() => {
    const answer = this.answer();
    if (!answer?.chart) {
      return null;
    }
    const labelIndex = answer.columns.indexOf(answer.chart.labelColumn);
    const valueIndex = answer.columns.indexOf(answer.chart.valueColumn);
    if (labelIndex < 0 || valueIndex < 0) {
      return null;
    }
    return {
      type: answer.chart.type,
      labels: answer.rows.map((row) => String(row[labelIndex] ?? '')),
      datasets: [
        {
          label: answer.chart.valueColumn,
          data: answer.rows.map((row) => Number(row[valueIndex] ?? 0)),
        },
      ] as ChartDataset[],
    };
  });

  protected useExample(question: string): void {
    this.form.setValue({ question });
    this.ask();
  }

  protected ask(): void {
    const question = this.form.controls.question.value.trim();
    if (!question || this.asking()) {
      return;
    }
    this.asking.set(true);
    this.aiApi
      .ask(question)
      .pipe(finalize(() => this.asking.set(false)))
      // 429 (rate limit) and other errors are shown as toasts by errorInterceptor.
      .subscribe({ next: (answer) => this.answer.set(answer), error: () => undefined });
  }
}
