import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MasterDataApi } from '@core/api/master-data.api';
import { OutletDto } from '@core/models';
import { NotificationService } from '@core/notifications/notification.service';

/** Admin: list, create and edit outlets. One form is used for both create and edit. */
@Component({
  selector: 'app-outlets-page',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header"><h1>Outlets</h1></div>

    <div class="grid grid--2">
      <section class="card table-wrap">
        <table class="table">
          <thead>
            <tr>
              <th>Code</th>
              <th>Name</th>
              <th>City</th>
              <th>Area</th>
              <th>Status</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            @for (outlet of outlets(); track outlet.id) {
              <tr>
                <td>{{ outlet.code }}</td>
                <td>{{ outlet.name }}</td>
                <td>{{ outlet.city }}</td>
                <td>{{ outlet.area }}</td>
                <td>
                  <span class="badge" [class.badge--success]="outlet.isActive">{{
                    outlet.isActive ? 'Active' : 'Inactive'
                  }}</span>
                </td>
                <td class="text-right">
                  <button type="button" class="btn btn--ghost btn--sm" (click)="edit(outlet)">
                    Edit
                  </button>
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="6" class="empty">No outlets.</td>
              </tr>
            }
          </tbody>
        </table>
      </section>

      <form class="card stack" [formGroup]="form" (ngSubmit)="save()">
        <h2>{{ editingId() ? 'Edit outlet' : 'New outlet' }}</h2>
        <div class="field">
          <label for="code">Code</label>
          <input id="code" class="input" formControlName="code" placeholder="PAT01" />
        </div>
        <div class="field">
          <label for="name">Name</label>
          <input id="name" class="input" formControlName="name" />
        </div>
        <div class="form-grid">
          <div class="field">
            <label for="city">City</label>
            <input id="city" class="input" formControlName="city" />
          </div>
          <div class="field">
            <label for="area">Area</label>
            <input id="area" class="input" formControlName="area" />
          </div>
        </div>
        @if (editingId()) {
          <label class="row"><input type="checkbox" formControlName="isActive" /> Active</label>
        }
        <div class="row">
          <button type="submit" class="btn" [disabled]="form.invalid || saving()">Save</button>
          @if (editingId()) {
            <button type="button" class="btn btn--ghost" (click)="cancel()">Cancel</button>
          }
        </div>
      </form>
    </div>
  `,
})
export class OutletsPage {
  private readonly api = inject(MasterDataApi);
  private readonly notifications = inject(NotificationService);

  protected readonly outlets = signal<OutletDto[]>([]);
  protected readonly editingId = signal<string | null>(null);
  protected readonly saving = signal(false);

  protected readonly form = inject(NonNullableFormBuilder).group({
    code: ['', [Validators.required, Validators.maxLength(20)]],
    name: ['', Validators.required],
    city: ['', Validators.required],
    area: ['', Validators.required],
    isActive: true,
  });

  constructor() {
    this.load();
  }

  protected edit(outlet: OutletDto): void {
    this.editingId.set(outlet.id);
    this.form.setValue({
      code: outlet.code,
      name: outlet.name,
      city: outlet.city,
      area: outlet.area,
      isActive: outlet.isActive,
    });
    // The code is part of every bill number, so it cannot change after creation.
    this.form.controls.code.disable();
  }

  protected cancel(): void {
    this.editingId.set(null);
    this.form.reset();
    this.form.controls.code.enable();
  }

  protected save(): void {
    const { code, name, city, area, isActive } = this.form.getRawValue();
    const id = this.editingId();
    const request$ = id
      ? this.api.updateOutlet(id, { name, city, area, isActive })
      : this.api.createOutlet({ code, name, city, area });

    this.saving.set(true);
    request$.subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.notifications.success('Outlet saved', saved.code);
        this.cancel();
        this.load();
      },
      error: () => this.saving.set(false),
    });
  }

  private load(): void {
    this.api
      .getOutlets()
      .subscribe({ next: (rows) => this.outlets.set(rows), error: () => undefined });
  }
}
