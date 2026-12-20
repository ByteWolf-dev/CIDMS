import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { errorMessage } from '../services/error-message';

@Component({
  selector: 'app-login-page',
  imports: [MatButtonModule, MatFormFieldModule, MatInputModule, ReactiveFormsModule],
  template: `
    <form class="panel" [formGroup]="form" (ngSubmit)="login()">
      <h1>Document Management System</h1>
      <p class="muted">Sign in to continue</p>
      <mat-form-field>
        <mat-label>Email</mat-label>
        <input matInput type="email" formControlName="email" autocomplete="username" />
        <mat-error>Enter a valid email address.</mat-error>
      </mat-form-field>
      <mat-form-field>
        <mat-label>Password</mat-label>
        <input
          matInput
          type="password"
          formControlName="password"
          autocomplete="current-password"
        />
        <mat-error>Enter your password.</mat-error>
      </mat-form-field>
      <p class="error" role="alert">{{ error() }}</p>
      <button mat-flat-button type="submit" [disabled]="form.invalid || pending()">
        {{ pending() ? 'Signing in…' : 'Sign in' }}
      </button>
    </form>
  `,
  styles: `
    form {
      display: flex;
      flex-direction: column;
      gap: 8px;
      max-width: 380px;
      margin: 10vh auto;
      padding: 32px;
    }
    p {
      margin: 0 0 8px;
    }
  `,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly pending = signal(false);
  protected readonly error = signal('');
  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected login(): void {
    const { email, password } = this.form.getRawValue();
    this.pending.set(true);
    this.error.set('');
    this.auth.login(email, password).subscribe({
      next: () => this.router.navigate(['/documents']),
      error: (error) => {
        this.error.set(errorMessage(error));
        this.pending.set(false);
      },
    });
  }
}
