import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, throwError } from 'rxjs';
import { ApiError } from './api-error';

/** Query parameters; the ones that are null or undefined aren't sent. */
export type Query = Record<string, string | number | boolean | null | undefined>;

/**
 * Calls the API. Paths are relative to `/api`, e.g. `get<MeResponse>('/me')`.
 * A failed call errors with `ApiError`. A `204` response emits null.
 */
@Injectable({ providedIn: 'root' })
export class ApiClient {
  private readonly http = inject(HttpClient);

  get<T>(path: string, query?: Query): Observable<T> {
    return this.request<T>('GET', path, { query });
  }

  post<T = void>(path: string, body?: unknown): Observable<T> {
    return this.request<T>('POST', path, { body });
  }

  put<T = void>(path: string, body: unknown): Observable<T> {
    return this.request<T>('PUT', path, { body });
  }

  patch<T = void>(path: string, body: unknown): Observable<T> {
    return this.request<T>('PATCH', path, { body });
  }

  private request<T>(
    method: string,
    path: string,
    { body, query = {} }: { body?: unknown; query?: Query },
  ): Observable<T> {
    let params = new HttpParams();
    for (const [name, value] of Object.entries(query)) {
      if (value !== null && value !== undefined) {
        params = params.set(name, value);
      }
    }

    return this.http
      .request<T>(method, `/api${path}`, { body, params, withCredentials: true })
      .pipe(
        catchError((error: unknown) =>
          throwError(() => (error instanceof HttpErrorResponse ? ApiError.from(error) : error)),
        ),
      );
  }
}
