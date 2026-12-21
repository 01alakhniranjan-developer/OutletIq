import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { MasterDataApi } from '@core/api/master-data.api';
import { CategoryDto, GST_RATES, ItemDto } from '@core/models';
import { NotificationService } from '@core/notifications/notification.service';

/** Admin: items and their categories. */
@Component({
  selector: 'app-items-page',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header"><h1>Items</h1></div>

    <div class="grid grid--2">
      <section class="card table-wrap">
        <table class="table">
          <thead>
            <tr>
              <th>SKU</th>
              <th>Name</th>
              <th>Category</th>
              <th class="num">GST %</th>
              <th>Unit</th>
              <th>Status</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            @for (item of items(); track item.id) {
              <tr>
                <td>{{ item.sku }}</td>
                <td>{{ item.name }}</td>
                <td>{{ item.categoryName }}</td>
                <td class="num">{{ item.gstRate }}</td>
                <td>{{ item.unit }}</td>
                <td>
                  <span class="badge" [class.badge--success]="item.isActive">{{
                    item.isActive ? 'Active' : 'Inactive'
                  }}</span>
                </td>
                <td class="text-right">
                  <button type="button" class="btn btn--ghost btn--sm" (click)="edit(item)">
                    Edit
                  </button>
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="7" class="empty">No items.</td>
              </tr>
            }
          </tbody>
        </table>
      </section>

      <div class="stack">
        <form class="card stack" [formGroup]="itemForm" (ngSubmit)="saveItem()">
          <h2>{{ editingId() ? 'Edit item' : 'New item' }}</h2>
          <div class="form-grid">
            <div class="field">
              <label for="sku">SKU</label>
              <input id="sku" class="input" formControlName="sku" />
            </div>
            <div class="field">
              <label for="unit">Unit</label>
              <input id="unit" class="input" formControlName="unit" placeholder="pcs, kg, ltr" />
            </div>
          </div>
          <div class="field">
            <label for="name">Name</label>
            <input id="name" class="input" formControlName="name" />
          </div>
          <div class="form-grid">
            <div class="field">
              <label for="category">Category</label>
              <select id="category" class="input" formControlName="categoryId">
                <option value="">Select…</option>
                @for (category of categories(); track category.id) {
                  <option [value]="category.id">{{ category.name }}</option>
                }
              </select>
            </div>
            <div class="field">
              <label for="gst">GST rate</label>
              <select id="gst" class="input" formControlName="gstRate">
                @for (rate of gstRates; track rate) {
                  <option [ngValue]="rate">{{ rate }}%</option>
                }
              </select>
            </div>
          </div>
          @if (editingId()) {
            <label class="row"><input type="checkbox" formControlName="isActive" /> Active</label>
          }
          <div class="row">
            <button type="submit" class="btn" [disabled]="itemForm.invalid">Save item</button>
            @if (editingId()) {
              <button type="button" class="btn btn--ghost" (click)="cancel()">Cancel</button>
            }
          </div>
        </form>

        <form class="card stack" [formGroup]="categoryForm" (ngSubmit)="saveCategory()">
          <h2>Categories</h2>
          <div class="row">
            @for (category of categories(); track category.id) {
              <span class="badge badge--neutral">{{ category.name }}</span>
            }
          </div>
          <div class="row">
            <input
              class="input"
              style="flex: 1"
              formControlName="name"
              placeholder="New category"
              aria-label="Category name"
            />
            <button type="submit" class="btn" [disabled]="categoryForm.invalid">Add</button>
          </div>
        </form>
      </div>
    </div>
  `,
})
export class ItemsPage {
  private readonly api = inject(MasterDataApi);
  private readonly notifications = inject(NotificationService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly gstRates = GST_RATES;
  protected readonly items = signal<ItemDto[]>([]);
  protected readonly categories = signal<CategoryDto[]>([]);
  protected readonly editingId = signal<string | null>(null);

  protected readonly itemForm = this.fb.group({
    sku: ['', Validators.required],
    name: ['', Validators.required],
    categoryId: ['', Validators.required],
    gstRate: [18, Validators.required],
    unit: ['pcs', Validators.required],
    isActive: true,
  });

  protected readonly categoryForm = this.fb.group({ name: ['', Validators.required] });

  constructor() {
    this.load();
  }

  protected edit(item: ItemDto): void {
    this.editingId.set(item.id);
    this.itemForm.setValue({
      sku: item.sku,
      name: item.name,
      categoryId: item.categoryId,
      gstRate: item.gstRate,
      unit: item.unit,
      isActive: item.isActive,
    });
    this.itemForm.controls.sku.disable();
  }

  protected cancel(): void {
    this.editingId.set(null);
    this.itemForm.reset();
    this.itemForm.controls.sku.enable();
  }

  protected saveItem(): void {
    const { sku, name, categoryId, gstRate, unit, isActive } = this.itemForm.getRawValue();
    const id = this.editingId();
    const request$ = id
      ? this.api.updateItem(id, { name, categoryId, gstRate, unit, isActive })
      : this.api.createItem({ sku, name, categoryId, gstRate, unit });

    request$.subscribe({
      next: (saved) => {
        this.notifications.success('Item saved', saved.name);
        this.cancel();
        this.load();
      },
      error: () => undefined,
    });
  }

  protected saveCategory(): void {
    this.api.createCategory(this.categoryForm.getRawValue().name.trim()).subscribe({
      next: (category) => {
        this.categories.update((list) =>
          [...list, category].sort((a, b) => a.name.localeCompare(b.name)),
        );
        this.categoryForm.reset();
      },
      error: () => undefined,
    });
  }

  private load(): void {
    forkJoin({ items: this.api.getItems(), categories: this.api.getCategories() }).subscribe({
      next: ({ items, categories }) => {
        this.items.set(items);
        this.categories.set(categories);
      },
      error: () => undefined,
    });
  }
}
