import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { AuthResponse, UserRole } from './models';

const STORAGE_KEY = 'helpdesk.auth';

/**
 * Holds the signed-in user in signals. Components read `user()` / `isStaff()`
 * and re-render automatically when the session changes.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly session = signal<AuthResponse | null>(this.restore());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.token ?? null);
  readonly isLoggedIn = computed(() => this.session() !== null);
  readonly isStaff = computed(() => this.hasRole('Agent', 'Admin'));
  readonly isAdmin = computed(() => this.hasRole('Admin'));

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>('/api/auth/login', { email, password })
      .pipe(tap((res) => this.store(res)));
  }

  register(displayName: string, email: string, password: string): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>('/api/auth/register', { displayName, email, password })
      .pipe(tap((res) => this.store(res)));
  }

  logout(redirect = true): void {
    localStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
    if (redirect) {
      void this.router.navigate(['/login']);
    }
  }

  hasRole(...roles: UserRole[]): boolean {
    const role = this.session()?.user.role;
    return !!role && roles.includes(role);
  }

  private store(res: AuthResponse): void {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(res));
    this.session.set(res);
  }

  private restore(): AuthResponse | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) return null;
      const saved = JSON.parse(raw) as AuthResponse;
      // Drop expired sessions instead of waiting for a 401.
      return new Date(saved.expiresAt).getTime() > Date.now() ? saved : null;
    } catch {
      return null;
    }
  }
}
