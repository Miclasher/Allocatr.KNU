import { HttpErrorResponse } from '@angular/common/http';

export interface ApiErrorItem {
  code: string;
  description: string;
}

/** `code` of an error whose response has no code, e.g. a network failure or a proxy error page. */
export const UNKNOWN_ERROR_CODE = 'Unknown';

/** A failed API call: the ProblemDetails of the response. `status` is 0 when there was no response. */
export class ApiError extends Error {
  override readonly name = 'ApiError';

  constructor(
    readonly status: number,
    readonly code: string,
    readonly detail: string,
    /** Validation errors; empty for other failures. */
    readonly errors: readonly ApiErrorItem[] = [],
  ) {
    super(detail);
  }

  static from(response: HttpErrorResponse): ApiError {
    // Not every failure has a ProblemDetails body: it can be null, text or a network ProgressEvent.
    const problem = (response.error ?? {}) as Record<string, unknown>;

    return new ApiError(
      response.status,
      text(problem['code']) ?? UNKNOWN_ERROR_CODE,
      text(problem['detail']) ??
        (response.status === 0 ? 'Немає зв’язку із сервером.' : 'Сталася неочікувана помилка.'),
      Array.isArray(problem['errors']) ? problem['errors'] : [],
    );
  }
}

function text(value: unknown): string | undefined {
  return typeof value === 'string' && value !== '' ? value : undefined;
}
