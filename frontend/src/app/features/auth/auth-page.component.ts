import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-auth-page',
  imports: [ReactiveFormsModule],
  templateUrl: './auth-page.component.html',
  styleUrl: './auth-page.component.css',
})
export class AuthPageComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly mode = signal<'login' | 'register'>('login');
  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    name: [''],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(6)]],
  });

  switchMode(nextMode: 'login' | 'register'): void {
    this.mode.set(nextMode);
    this.errorMessage.set(null);

    const nameControl = this.form.controls.name;
    if (nextMode === 'register') {
      nameControl.setValidators([Validators.required, Validators.minLength(2), Validators.maxLength(100)]);
    } else {
      nameControl.clearValidators();
    }
    nameControl.updateValueAndValidity();
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    const { name, email, password } = this.form.getRawValue();
    const request$ =
      this.mode() === 'login'
        ? this.authService.login({ email, password })
        : this.authService.register({ name, email, password });

    request$.subscribe({
      next: () => {
        this.submitting.set(false);
        this.router.navigate(['/tasks']);
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        const detail = err.error?.detail || err.error?.title;
        if (err.status === 0) {
          this.errorMessage.set('Cannot reach the API server. Make sure the .NET backend is running on port 5231.');
        } else {
          this.errorMessage.set(detail || 'Authentication failed. Check your credentials and try again.');
        }
      },
    });
  }
}
