import { HttpClient, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable, firstValueFrom, throwError } from 'rxjs';
import { ApiClient } from './api-client';
import { ApiError, UNKNOWN_ERROR_CODE } from './api-error';

describe('ApiClient', () => {
  let api: ApiClient;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(ApiClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  const errorOf = (call: Observable<unknown>): Promise<ApiError> =>
    firstValueFrom(call).then(
      () => {
        throw new Error('The call should have failed');
      },
      (error: ApiError) => error,
    );

  it('gets from /api with the cookie', async () => {
    const result = firstValueFrom(api.get<{ id: string }>('/things'));

    const call = http.expectOne('/api/things');
    expect(call.request.method).toBe('GET');
    expect(call.request.withCredentials).toBe(true);
    call.flush({ id: '1' });
    expect(await result).toEqual({ id: '1' });
  });

  it('sends query values, including falsy ones, but not null or undefined', () => {
    api.get('/things', { page: 0, onlyFree: false, q: '', a: null, b: undefined }).subscribe();
    http.expectOne('/api/things?page=0&onlyFree=false&q=').flush([]);
  });

  it('encodes query values', () => {
    api.get('/things', { q: 'a+b & c' }).subscribe();
    const { request } = http.expectOne((r) => r.url === '/api/things');
    expect(request.urlWithParams).toBe('/api/things?q=a%2Bb%20%26%20c');
  });

  it.each(['post', 'put', 'patch'] as const)('sends the body and the cookie with %s', (method) => {
    api[method]('/things', { name: 'x' }).subscribe();

    const { request } = http.expectOne('/api/things');
    expect(request.method).toBe(method.toUpperCase());
    expect(request.body).toEqual({ name: 'x' });
    expect(request.withCredentials).toBe(true);
  });

  it('emits null for 204', async () => {
    const result = firstValueFrom(api.post('/things'));
    http.expectOne('/api/things').flush(null, { status: 204, statusText: 'No Content' });
    expect(await result).toBeNull();
  });

  it('maps ProblemDetails to ApiError', async () => {
    const error = errorOf(api.post('/invitations', {}));
    http
      .expectOne('/api/invitations')
      .flush(
        { title: 'Conflict', detail: 'Ліміт вичерпано', code: 'Invitations.LimitReached' },
        { status: 409, statusText: 'Conflict' },
      );

    expect(await error).toBeInstanceOf(ApiError);
    expect(await error).toMatchObject({
      status: 409,
      code: 'Invitations.LimitReached',
      detail: 'Ліміт вичерпано',
      message: 'Ліміт вичерпано',
      errors: [],
    });
  });

  it('maps validation errors', async () => {
    const errors = [{ code: 'Email.Required', description: 'Вкажіть пошту' }];
    const error = errorOf(api.post('/auth/register', {}));
    http
      .expectOne('/api/auth/register')
      .flush(
        { detail: 'Invalid', code: 'Validation.General', errors },
        { status: 400, statusText: 'Bad Request' },
      );

    expect(await error).toMatchObject({ status: 400, code: 'Validation.General', errors });
  });

  it.each([
    ['no body', null],
    ['a text body', '<html>Bad gateway</html>'],
    ['a body without the expected fields', { code: 5, detail: '', errors: { email: ['x'] } }],
  ])('handles a failure with %s', async (_, body) => {
    const error = errorOf(api.get('/things'));
    http.expectOne('/api/things').flush(body, { status: 502, statusText: 'Bad Gateway' });

    expect(await error).toMatchObject({
      status: 502,
      code: UNKNOWN_ERROR_CODE,
      detail: 'Сталася неочікувана помилка.',
      errors: [],
    });
  });

  it('maps a network failure to status 0', async () => {
    const error = errorOf(api.get('/things'));
    http.expectOne('/api/things').error(new ProgressEvent('error'));

    expect(await error).toMatchObject({
      status: 0,
      code: UNKNOWN_ERROR_CODE,
      detail: 'Немає зв’язку із сервером.',
    });
  });

  it('passes on errors that are not HTTP errors', async () => {
    const bug = new Error('bug');
    vi.spyOn(TestBed.inject(HttpClient), 'request').mockReturnValue(throwError(() => bug));
    expect(await errorOf(api.get('/things'))).toBe(bug);
  });
});
