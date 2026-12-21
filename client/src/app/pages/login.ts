import { Component, DestroyRef, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Auth } from '../core/auth';
import { errorText } from '../core/api';
import { nonBlank } from '../core/validation';
@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  template: ` <section class="workspace login-panel">
    <h1>Вход</h1>
    <form [formGroup]="form" (ngSubmit)="login()" novalidate>
      <div class="field">
        <label for="username">Логин</label
        ><input
          id="username"
          formControlName="username"
          autocomplete="username"
          maxlength="100"
          [attr.aria-invalid]="invalid('username')"
          [attr.aria-describedby]="invalid('username') ? 'username-error' : null"
        />
        @if (invalid('username')) {
          <span id="username-error" class="field-error">Введите логин.</span>
        }
      </div>
      <div class="field">
        <label for="password">Пароль</label
        ><input
          id="password"
          type="password"
          formControlName="password"
          autocomplete="current-password"
          maxlength="200"
          [attr.aria-invalid]="invalid('password')"
          [attr.aria-describedby]="invalid('password') ? 'password-error' : null"
        />
        @if (invalid('password')) {
          <span id="password-error" class="field-error">Введите пароль.</span>
        }
      </div>
      @if (error()) {
        <p class="error-message" role="alert">{{ error() }}</p>
      }
      <button class="button primary full-width" type="submit" [disabled]="busy()">
        {{ busy() ? 'Вход…' : 'Войти' }}
      </button>
      <button
        class="button full-width guest-button"
        type="button"
        (click)="guest()"
        [disabled]="busy()"
      >
        Войти как гость
      </button>
    </form>
  </section>`,
})
export class Login {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly form = new FormGroup({
    username: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, nonBlank, Validators.maxLength(100)],
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(200)],
    }),
  });
  invalid(key: 'username' | 'password') {
    const field = this.form.controls[key];
    return field.touched && field.invalid;
  }
  login() {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy()) return;
    const { username, password } = this.form.getRawValue();
    this.run(this.auth.login(username, password));
  }
  guest() {
    if (!this.busy()) this.run(this.auth.guest());
  }
  private run(request: ReturnType<Auth['guest']>) {
    this.busy.set(true);
    this.error.set('');
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.busy.set(false);
        const target = this.route.snapshot.queryParamMap.get('returnUrl');
        void this.router.navigateByUrl(
          target?.startsWith('/') && !target.startsWith('//') && !target.startsWith('/login')
            ? target
            : '/assessment',
        );
      },
      error: (error) => {
        this.busy.set(false);
        this.error.set(errorText(error));
      },
    });
  }
}
