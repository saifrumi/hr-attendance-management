import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, tap, throwError } from 'rxjs';
import { Role, Session } from './models';
import { Notify } from './notify';

const KEY = 'hr-session';

@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  readonly session = signal<Session | null>(load());
  readonly isAdmin = computed(() => this.session()?.role === 'Admin');

  login(username: string, password: string) {
    return this.http.post<Session>('/api/auth/login', { username, password }).pipe(
      tap((session) => {
        sessionStorage.setItem(KEY, JSON.stringify(session));
        this.session.set(session);
        this.router.navigateByUrl('/');
      }),
    );
  }

  logout() {
    sessionStorage.removeItem(KEY);
    this.session.set(null);
    this.router.navigateByUrl('/login');
  }

  home() {
    return this.isAdmin() ? '/dashboard' : '/my';
  }
}

function load(): Session | null {
  const raw = sessionStorage.getItem(KEY);
  if (!raw) return null;
  const session = JSON.parse(raw) as Session;
  return new Date(session.expiresUtc) > new Date() ? session : null;
}

export const apiInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(Auth);
  const notify = inject(Notify);
  const token = auth.session()?.token;
  if (token) req = req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401 && token) auth.logout();
      else notify.error(describe(error));
      return throwError(() => error);
    }),
  );
};

function describe(error: HttpErrorResponse): string {
  const validation = Object.values(error.error?.errors ?? {}).flat().join(' ');
  if (validation) return validation;
  if (error.error?.title) return error.error.title;
  if (error.status === 429) return 'Too many attempts. Please wait a minute.';
  return 'The request failed. Please try again.';
}

export function requireRole(role?: Role): CanActivateFn {
  return () => {
    const auth = inject(Auth);
    const router = inject(Router);
    const session = auth.session();
    if (!session) return router.parseUrl('/login');
    return !role || session.role === role ? true : router.parseUrl(auth.home());
  };
}
