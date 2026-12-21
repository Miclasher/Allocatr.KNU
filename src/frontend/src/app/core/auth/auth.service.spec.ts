import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { fakeMe } from '../testing/me';
import { AuthService } from './auth.service';

const noContent = { status: 204, statusText: 'No Content' };
const unauthorized = { status: 401, statusText: 'Unauthorized' };

describe('AuthService', () => {
  let auth: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  const signIn = () => {
    auth.refreshMe().subscribe();
    http.expectOne('/api/me').flush(fakeMe());
  };

  it('knows nothing before the first load', () => {
    expect(auth.me()).toBeUndefined();
    expect(auth.hasPermission('catalog:read')).toBe(false);
  });

  it('loads the user once for concurrent and later callers', async () => {
    const both = Promise.all([firstValueFrom(auth.ensureMe()), firstValueFrom(auth.ensureMe())]);
    http.expectOne('/api/me').flush(fakeMe());

    expect(await both).toEqual([fakeMe(), fakeMe()]);
    expect(await firstValueFrom(auth.ensureMe())).toEqual(fakeMe());
    expect(auth.me()).toEqual(fakeMe());
  });

  it('treats 401 as signed out and remembers it', async () => {
    const me = firstValueFrom(auth.ensureMe());
    http.expectOne('/api/me').flush(null, unauthorized);

    expect(await me).toBeNull();
    expect(auth.me()).toBeNull();
    expect(await firstValueFrom(auth.ensureMe())).toBeNull();
  });

  it('passes on other failures and tries again next time', async () => {
    const failed = firstValueFrom(auth.ensureMe());
    http.expectOne('/api/me').flush(null, { status: 500, statusText: 'Error' });
    await expect(failed).rejects.toMatchObject({ status: 500 });
    expect(auth.me()).toBeUndefined();

    const me = firstValueFrom(auth.ensureMe());
    http.expectOne('/api/me').flush(fakeMe());
    expect(await me).toEqual(fakeMe());
  });

  it('refetches the user on refreshMe', () => {
    signIn();
    auth.refreshMe().subscribe();
    http.expectOne('/api/me').flush(fakeMe({ firstName: 'Олег' }));
    expect(auth.me()?.firstName).toBe('Олег');
  });

  it('checks permissions', () => {
    signIn();
    expect(auth.hasPermission('student:preferences')).toBe(true);
    expect(auth.hasPermission('audit:read')).toBe(false);
  });

  it('logs in', () => {
    const credentials = { email: 'a@knu.ua', password: 'throwaway' };
    auth.login(credentials).subscribe();

    const call = http.expectOne('/api/auth/login');
    expect(call.request.body).toEqual(credentials);
    call.flush(fakeMe());
    expect(auth.me()).toEqual(fakeMe());
  });

  it('stays signed out when login fails', async () => {
    const login = firstValueFrom(auth.login({ email: 'a@knu.ua', password: 'wrong' }));
    http.expectOne('/api/auth/login').flush({ code: 'Auth.InvalidCredentials' }, unauthorized);

    await expect(login).rejects.toMatchObject({ status: 401, code: 'Auth.InvalidCredentials' });
    expect(auth.me()).toBeUndefined();
  });

  it('registers without signing in', async () => {
    const request = { email: 'a@knu.ua', password: 'x', firstName: 'А', lastName: 'Б' };
    const result = firstValueFrom(auth.register(request));

    const call = http.expectOne('/api/auth/register');
    expect(call.request.body).toEqual(request);
    call.flush({ userId: 'user-1' });
    expect(await result).toEqual({ userId: 'user-1' });
    expect(auth.me()).toBeUndefined();
  });

  it('loads the user after verifying the email', () => {
    auth.verifyEmail({ email: 'a@knu.ua', code: '123456' }).subscribe();

    const call = http.expectOne('/api/auth/verify-email');
    expect(call.request.body).toEqual({ email: 'a@knu.ua', code: '123456' });
    call.flush(null, noContent);
    http.expectOne('/api/me').flush(fakeMe());
    expect(auth.me()).toEqual(fakeMe());
  });

  it("doesn't load the user when the code is wrong", async () => {
    const result = firstValueFrom(auth.verifyEmail({ email: 'a@knu.ua', code: '000000' }));
    http
      .expectOne('/api/auth/verify-email')
      .flush({ code: 'Auth.InvalidCode' }, { status: 400, statusText: 'Bad Request' });

    await expect(result).rejects.toMatchObject({ code: 'Auth.InvalidCode' });
  });

  it('resends the code', () => {
    auth.resendCode('a@knu.ua').subscribe();
    const call = http.expectOne('/api/auth/resend-code');
    expect(call.request.body).toEqual({ email: 'a@knu.ua' });
    call.flush(null, noContent);
  });

  it('forgets the user on logout', () => {
    signIn();
    auth.logout().subscribe();
    http.expectOne('/api/auth/logout').flush(null, noContent);
    expect(auth.me()).toBeNull();
  });

  it('ignores a /me response that arrives after logout', () => {
    signIn();
    auth.refreshMe().subscribe();
    const me = http.expectOne('/api/me');

    auth.logout().subscribe();
    http.expectOne('/api/auth/logout').flush(null, noContent);
    me.flush(fakeMe());

    expect(auth.me()).toBeNull();
  });

  it('ignores a signed-out /me response that arrives after login', async () => {
    const result = firstValueFrom(auth.ensureMe());
    const me = http.expectOne('/api/me');

    auth.login({ email: 'a@knu.ua', password: 'throwaway' }).subscribe();
    http.expectOne('/api/auth/login').flush(fakeMe());
    me.flush(null, unauthorized);

    expect(auth.me()).toEqual(fakeMe());
    expect(await result).toEqual(fakeMe());
  });

  it('ignores a signed-out /me response that arrives after verifying the email', () => {
    auth.ensureMe().subscribe();
    const old = http.expectOne('/api/me');

    auth.verifyEmail({ email: 'a@knu.ua', code: '123456' }).subscribe();
    http.expectOne('/api/auth/verify-email').flush(null, noContent);
    http
      .expectOne((request) => request.url === '/api/me' && request !== old.request)
      .flush(fakeMe());
    old.flush(null, unauthorized);

    expect(auth.me()).toEqual(fakeMe());
  });

  it('keeps the user when logout fails', async () => {
    signIn();
    const logout = firstValueFrom(auth.logout());
    http.expectOne('/api/auth/logout').flush(null, { status: 500, statusText: 'Error' });

    await expect(logout).rejects.toMatchObject({ status: 500 });
    expect(auth.me()).toEqual(fakeMe());
  });
});
