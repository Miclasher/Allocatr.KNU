import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { AuthService } from './auth.service';

/**
 * Sends the user to the login page when the session has expired. Two kinds of call handle their own
 * 401: `/api/auth/*` (wrong credentials) and `/api/me` (how AuthService and the guards find out
 * that nobody is signed in).
 */
export const unauthorizedInterceptor: HttpInterceptorFn = (request, next) => {
  if (request.url.startsWith('/api/auth/') || request.url === '/api/me') {
    return next(request);
  }

  const auth = inject(AuthService);
  const router = inject(Router);

  return next(request).pipe(
    tap({
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 401) {
          auth.clear();
          void router.navigateByUrl('/auth/login');
        }
      },
    }),
  );
};
