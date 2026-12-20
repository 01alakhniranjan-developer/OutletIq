import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';

interface DemoUser {
  userName: string;
  password: string;
  role: string;
}

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './login-page.html',
  styleUrl: './login-page.scss',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** Bound from the `?returnUrl=` query param thanks to withComponentInputBinding(). */
  readonly returnUrl = input<string>();

  // NonNullableFormBuilder: reset() goes back to '' instead of null, so the value type is plain `string`.
  protected readonly form = inject(NonNullableFormBuilder).group({
    userName: ['', Validators.required],
    password: ['', Validators.required],
  });

  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly demoUsers: DemoUser[] = [
    { userName: 'admin', password: 'Admin@123', role: 'Admin' },
    { userName: 'area.manager', password: 'Area@123', role: 'Area manager' },
    { userName: 'manager.pat01', password: 'Manager@123', role: 'Outlet manager' },
    { userName: 'cashier.pat01', password: 'Cashier@123', role: 'Cashier' },
  ];

  protected useDemo(user: DemoUser): void {
    this.form.setValue({ userName: user.userName, password: user.password });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.errorMessage.set(null);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigateByUrl(this.returnUrl() || '/'),
      error: (error: HttpErrorResponse) => {
        this.submitting.set(false);
        this.errorMessage.set(
          error.status === 401 ? 'Wrong user name or password.' : 'Sign in failed. Try again.',
        );
      },
    });
  }
}
