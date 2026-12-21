import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import {
  FormControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { forkJoin } from 'rxjs';
import { MasterDataApi } from '@core/api/master-data.api';
import { ALL_ROLES, OutletDto, Role, UserDto } from '@core/models';
import { NotificationService } from '@core/notifications/notification.service';

/** Admin: list users and create new ones with a role and outlet access. */
@Component({
  selector: 'app-users-page',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header"><h1>Users</h1></div>

    <div class="grid grid--2">
      <section class="card table-wrap">
        <table class="table">
          <thead>
            <tr>
              <th>User name</th>
              <th>Full name</th>
              <th>Role</th>
              <th>Outlets</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            @for (user of users(); track user.id) {
              <tr>
                <td>{{ user.userName }}</td>
                <td>{{ user.fullName }}</td>
                <td>
                  <span class="badge badge--neutral">{{ user.role }}</span>
                </td>
                <td>{{ outletCodes(user) }}</td>
                <td>
                  <span class="badge" [class.badge--success]="user.isActive">{{
                    user.isActive ? 'Active' : 'Inactive'
                  }}</span>
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="5" class="empty">No users.</td>
              </tr>
            }
          </tbody>
        </table>
      </section>

      <form class="card stack" [formGroup]="form" (ngSubmit)="save()">
        <h2>New user</h2>
        <div class="form-grid">
          <div class="field">
            <label for="userName">User name</label>
            <input id="userName" class="input" formControlName="userName" autocomplete="off" />
          </div>
          <div class="field">
            <label for="fullName">Full name</label>
            <input id="fullName" class="input" formControlName="fullName" />
          </div>
        </div>
        <div class="form-grid">
          <div class="field">
            <label for="password">Initial password</label>
            <input
              id="password"
              class="input"
              type="password"
              formControlName="password"
              autocomplete="new-password"
            />
            @if (form.controls.password.touched && form.controls.password.invalid) {
              <span class="error-text">At least 8 characters.</span>
            }
          </div>
          <div class="field">
            <label for="role">Role</label>
            <select id="role" class="input" formControlName="role">
              @for (role of roles; track role) {
                <option [value]="role">{{ role }}</option>
              }
            </select>
          </div>
        </div>
        <div class="field">
          <label for="outlets">Outlets</label>
          <!-- A multi-select bound to a FormControl<string[]> gives the outletIds array directly. -->
          <select id="outlets" class="input" multiple size="6" formControlName="outletIds">
            @for (outlet of outlets(); track outlet.id) {
              <option [value]="outlet.id">{{ outlet.code }} · {{ outlet.name }}</option>
            }
          </select>
          <small class="muted"
            >Ctrl/Cmd + click to pick more than one. Cashiers and outlet managers need exactly
            one.</small
          >
        </div>
        <button type="submit" class="btn" [disabled]="form.invalid || saving()">Create user</button>
      </form>
    </div>
  `,
})
export class UsersPage {
  private readonly api = inject(MasterDataApi);
  private readonly notifications = inject(NotificationService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly roles = ALL_ROLES;
  protected readonly users = signal<UserDto[]>([]);
  protected readonly outlets = signal<OutletDto[]>([]);
  protected readonly saving = signal(false);

  protected readonly form = this.fb.group({
    userName: ['', [Validators.required, Validators.maxLength(50)]],
    fullName: ['', Validators.required],
    password: ['', [Validators.required, Validators.minLength(8)]],
    role: this.fb.control<Role>('Cashier'),
    outletIds: new FormControl<string[]>([], { nonNullable: true }),
  });

  constructor() {
    this.load();
  }

  protected outletCodes(user: UserDto): string {
    return user.outlets.map((o) => o.code).join(', ') || '—';
  }

  protected save(): void {
    this.saving.set(true);
    this.api.createUser(this.form.getRawValue()).subscribe({
      next: (user) => {
        this.saving.set(false);
        this.notifications.success('User created', user.userName);
        this.form.reset();
        this.load();
      },
      error: () => this.saving.set(false),
    });
  }

  private load(): void {
    forkJoin({ users: this.api.getUsers(), outlets: this.api.getOutlets() }).subscribe({
      next: ({ users, outlets }) => {
        this.users.set(users);
        this.outlets.set(outlets);
      },
      error: () => undefined,
    });
  }
}
