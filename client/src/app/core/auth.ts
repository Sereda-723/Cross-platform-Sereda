import { computed, inject, Injectable, signal } from '@angular/core';
import { HttpClient, HttpInterceptorFn } from '@angular/common/http';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, tap, throwError } from 'rxjs';
import { Session, TokenResponse } from './models';

@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly key = 'fuel-quality-session';
  private readonly current = signal<Session | null>(null);
  readonly session = this.current.asReadonly();
  readonly isAdmin = computed(() => this.current()?.role === 'admin');
  private timer?: ReturnType<typeof setTimeout>;

  constructor() {
    try {
      const saved = JSON.parse(sessionStorage.getItem(this.key) ?? 'null') as Session | null;
      if (
        saved &&
        typeof saved.token === 'string' &&
        ['admin', 'guest'].includes(saved.role) &&
        Date.parse(saved.expiresAtUtc) > Date.now()
      )
        this.set(saved);
      else this.clear();
    } catch {
      this.clear();
    }
  }
  login(username: string, password: string) {
    return this.http
      .post<TokenResponse>('/api/auth/login', { username: username.trim(), password })
      .pipe(tap((token) => this.set({ ...token, username: username.trim() })));
  }
  guest() {
    return this.http
      .get<TokenResponse>('/api/auth/token')
      .pipe(tap((token) => this.set({ ...token, username: 'guest' })));
  }
  private set(session: Session) {
    clearTimeout(this.timer);
    this.current.set(session);
    try {
      sessionStorage.setItem(this.key, JSON.stringify(session));
    } catch {
      /* Session still works in memory. */
    }
    this.timer = setTimeout(
      () => {
        this.clear();
        void this.router.navigate(['/login']);
      },
      Math.max(0, Date.parse(session.expiresAtUtc) - Date.now()),
    );
  }
  clear() {
    clearTimeout(this.timer);
    this.current.set(null);
    try {
      sessionStorage.removeItem(this.key);
    } catch {
      /* Storage may be disabled. */
    }
  }
}
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(Auth);
  const router = inject(Router);
  const token = auth.session()?.token;
  const ownApi = request.url.startsWith('/api/');
  const login = request.url.startsWith('/api/auth/');
  const authorized =
    ownApi && !login && token
      ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : request;
  return next(authorized).pipe(
    catchError((error) => {
      if (ownApi && !login && error.status === 401) {
        auth.clear();
        void router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
      }
      return throwError(() => error);
    }),
  );
};
export const signedIn: CanActivateFn = (_route, state) => {
  const auth = inject(Auth);
  return auth.session()
    ? true
    : inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};
export const adminOnly: CanActivateFn = (_route, state) => {
  const auth = inject(Auth);
  const router = inject(Router);
  if (!auth.session())
    return router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
  return auth.isAdmin() || router.createUrlTree(['/checks']);
};
