import { Injectable, inject, signal } from '@angular/core';
import {
  Observable,
  catchError,
  defer,
  finalize,
  map,
  of,
  shareReplay,
  switchMap,
  tap,
  throwError,
} from 'rxjs';
import { ApiClient } from '../api/api-client';
import { ApiError } from '../api/api-error';
import {
  LoginRequest,
  MeResponse,
  Permission,
  RegisterRequest,
  RegisterResponse,
  VerifyEmailRequest,
} from '../api/models';

/** The signed-in user. The token itself is in an httpOnly cookie that the SPA can't read. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(ApiClient);
  private readonly meState = signal<MeResponse | null | undefined>(undefined);
  private pendingMe?: Observable<MeResponse | null>;
  /** Changes on every sign-in and sign-out, so that an older `/me` response can be ignored. */
  private session = 0;

  /** The current user; null when signed out, undefined until the first load. */
  readonly me = this.meState.asReadonly();

  /** The current user, fetched only if it isn't loaded yet. Guards that run together share one call. */
  ensureMe(): Observable<MeResponse | null> {
    return defer(() => {
      const me = this.me();
      if (me !== undefined) {
        return of(me);
      }
      return (this.pendingMe ??= this.refreshMe().pipe(
        finalize(() => (this.pendingMe = undefined)),
        shareReplay(1),
      ));
    });
  }

  /** Refetches the current user, e.g. after onboarding or verification. */
  refreshMe(): Observable<MeResponse | null> {
    return defer(() => {
      const session = this.session;

      return this.api.get<MeResponse>('/me').pipe(
        catchError((error: unknown) =>
          error instanceof ApiError && error.status === 401 ? of(null) : throwError(() => error),
        ),
        map((me) => {
          if (session === this.session) {
            this.meState.set(me);
          }
          return this.me() ?? null;
        }),
      );
    });
  }

  hasPermission(permission: Permission): boolean {
    return this.me()?.permissions.includes(permission) ?? false;
  }

  register(request: RegisterRequest): Observable<RegisterResponse> {
    return this.api.post<RegisterResponse>('/auth/register', request);
  }

  /** Verifies the email, which also signs the user in. */
  verifyEmail(request: VerifyEmailRequest): Observable<MeResponse | null> {
    return this.api.post('/auth/verify-email', request).pipe(
      tap(() => this.startSession(undefined)),
      switchMap(() => this.refreshMe()),
    );
  }

  resendCode(email: string): Observable<void> {
    return this.api.post('/auth/resend-code', { email });
  }

  login(request: LoginRequest): Observable<MeResponse> {
    return this.api
      .post<MeResponse>('/auth/login', request)
      .pipe(tap((me) => this.startSession(me)));
  }

  logout(): Observable<void> {
    return this.api.post('/auth/logout').pipe(tap(() => this.clear()));
  }

  /** Forgets the user without calling the API, e.g. when the session has expired. */
  clear(): void {
    this.startSession(null);
  }

  private startSession(me: MeResponse | null | undefined): void {
    this.session++;
    this.pendingMe = undefined;
    this.meState.set(me);
  }
}
