import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import {
  FormArray,
  FormControl,
  FormGroup,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { catchError, EMPTY, filter, finalize, switchMap, tap } from 'rxjs';
import { StockApi } from '@core/api/stock.api';
import { AuthService } from '@core/auth/auth.service';
import { MANAGER_ROLES, StockDto } from '@core/models';
import { NotificationService } from '@core/notifications/notification.service';
import { OutletContextService } from '@core/outlet/outlet-context.service';

/** Strongly typed shape of one stock-in line in the FormArray. */
type StockInLineForm = FormGroup<{
  itemId: FormControl<string>;
  quantity: FormControl<number>;
}>;

@Component({
  selector: 'app-stock-page',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './stock-page.html',
})
export class StockPage {
  private readonly stockApi = inject(StockApi);
  private readonly notifications = inject(NotificationService);
  private readonly fb = inject(NonNullableFormBuilder);
  protected readonly outletContext = inject(OutletContextService);

  protected readonly canManage = inject(AuthService).hasRole(...MANAGER_ROLES);

  protected readonly stock = signal<StockDto[]>([]);
  protected readonly lowStock = signal<StockDto[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly onlyLow = signal(false);
  /** itemId of the row whose reorder level is being edited inline. */
  protected readonly editingItemId = signal<string | null>(null);

  protected readonly visibleStock = computed(() =>
    this.onlyLow() ? this.stock().filter((s) => s.isLow) : this.stock(),
  );

  protected readonly stockInForm = this.fb.group({
    reference: ['', [Validators.required, Validators.maxLength(100)]],
    lines: this.fb.array<StockInLineForm>([this.newLine()]),
  });

  protected readonly reorderControl = this.fb.control(0, [Validators.required, Validators.min(0)]);

  constructor() {
    toObservable(this.outletContext.selectedOutletId)
      .pipe(
        filter((id): id is string => !!id),
        tap(() => this.loading.set(true)),
        switchMap((outletId) =>
          this.stockApi.getStock(outletId).pipe(
            finalize(() => this.loading.set(false)),
            catchError(() => EMPTY),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((rows) => this.stock.set(rows));

    this.loadLowStock();
  }

  protected get lines(): FormArray<StockInLineForm> {
    return this.stockInForm.controls.lines;
  }

  protected addLine(): void {
    this.lines.push(this.newLine());
  }

  protected removeLine(index: number): void {
    if (this.lines.length > 1) {
      this.lines.removeAt(index);
    }
  }

  protected submitStockIn(): void {
    const outletId = this.outletContext.selectedOutletId();
    if (!outletId || this.stockInForm.invalid) {
      this.stockInForm.markAllAsTouched();
      return;
    }
    const { reference, lines } = this.stockInForm.getRawValue();
    this.saving.set(true);
    this.stockApi
      .stockIn({ outletId, reference, lines })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.notifications.success('Stock received', `${lines.length} item(s) added`);
          this.stockInForm.reset();
          this.lines.clear();
          this.addLine();
          this.reload();
        },
        error: () => undefined,
      });
  }

  protected startEdit(row: StockDto): void {
    this.reorderControl.setValue(row.reorderLevel);
    this.editingItemId.set(row.itemId);
  }

  protected saveReorderLevel(row: StockDto): void {
    if (this.reorderControl.invalid) {
      return;
    }
    const reorderLevel = this.reorderControl.value;
    this.stockApi
      .setReorderLevel({ outletId: row.outletId, itemId: row.itemId, reorderLevel })
      .subscribe({
        next: () => {
          // Update the row locally instead of reloading the whole table.
          this.stock.update((rows) =>
            rows.map((r) =>
              r.itemId === row.itemId
                ? { ...r, reorderLevel, isLow: r.quantity <= reorderLevel }
                : r,
            ),
          );
          this.editingItemId.set(null);
          this.loadLowStock();
        },
        error: () => undefined,
      });
  }

  private reload(): void {
    const outletId = this.outletContext.selectedOutletId();
    if (outletId) {
      this.stockApi
        .getStock(outletId)
        .subscribe({ next: (rows) => this.stock.set(rows), error: () => undefined });
    }
    this.loadLowStock();
  }

  private loadLowStock(): void {
    this.stockApi
      .getLowStock()
      .subscribe({ next: (rows) => this.lowStock.set(rows), error: () => undefined });
  }

  private newLine(): StockInLineForm {
    return this.fb.group({
      itemId: ['', Validators.required],
      quantity: [1, [Validators.required, Validators.min(0.001)]],
    });
  }
}
