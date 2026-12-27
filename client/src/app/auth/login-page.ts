import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from './auth-service';

@Component({
  selector: 'app-login-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
  ],
  templateUrl: './login-page.html',
  styleUrl: './login-page.scss',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    username: ['', Validators.required],
    password: ['', Validators.required],
  });

  protected readonly isSubmitting = signal(false);

  // The interceptor adds "expired" to the address when the server rejects an old token.
  protected readonly message = signal(
    inject(ActivatedRoute).snapshot.queryParamMap.has('expired')
      ? 'Your login has expired. Please log in again.'
      : '',
  );

  protected logIn(): void {
    if (this.form.invalid || this.isSubmitting()) {
      return;
    }

    const { username, password } = this.form.getRawValue();
    this.message.set('');
    this.isSubmitting.set(true);

    this.auth.login(username, password).subscribe({
      next: () => this.router.navigate(['/']),
      error: (error: HttpErrorResponse) => {
        this.message.set(toMessage(error.status));
        this.isSubmitting.set(false);
      },
    });
  }
}

function toMessage(status: number): string {
  switch (status) {
    case 401:
      return 'Wrong username or password.';
    case 429:
      return 'Too many login attempts. Try again in a minute.';
    default:
      return 'The server is not available. Please try again later.';
  }
}
