import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, map, of, switchMap, tap } from 'rxjs';
import { User } from '../models/user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  readonly user = signal<User | null>(null);
  readonly isAdmin = computed(() => this.user()?.roles.includes('Admin') ?? false);
  readonly canReview = computed(
    () => this.isAdmin() || (this.user()?.roles.includes('Reviewer') ?? false),
  );

  /** Runs once before the app starts: gets an antiforgery token and checks for an existing session. */
  initialize(): Observable<unknown> {
    return this.refreshAntiforgeryToken().pipe(
      switchMap(() => this.http.get<User>('/api/auth/me')),
      tap((user) => this.user.set(user)),
      catchError(() => of(null)),
    );
  }

  login(email: string, password: string): Observable<User> {
    return this.http.post<User>('/api/auth/login', { email, password }).pipe(
      // The antiforgery token belongs to a user, so a new one is needed after login and logout.
      switchMap((user) => this.refreshAntiforgeryToken().pipe(map(() => user))),
      tap((user) => this.user.set(user)),
    );
  }

  logout(): Observable<void> {
    return this.http.post<void>('/api/auth/logout', null).pipe(
      switchMap(() => this.refreshAntiforgeryToken()),
      tap(() => this.user.set(null)),
    );
  }

  /** The server sets the XSRF-TOKEN cookie. Angular copies it into the X-XSRF-TOKEN header by itself. */
  refreshAntiforgeryToken(): Observable<void> {
    return this.http.get<void>('/api/auth/antiforgery');
  }
}
