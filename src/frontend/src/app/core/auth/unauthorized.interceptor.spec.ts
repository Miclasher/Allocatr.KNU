import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../api/api-client';
import { fakeMe } from '../testing/me';
import { AuthService } from './auth.service';
import { unauthorizedInterceptor } from './unauthorized.interceptor';

describe('unauthorizedInterceptor', () => {
  let auth: AuthService;
  let http: HttpTestingController;
  let navigate: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([unauthorizedInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
    navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    auth.refreshMe().subscribe();
    http.expectOne('/api/me').flush(fakeMe());
  });

  const fail = async (path: string, status: number) => {
    const call = firstValueFrom(TestBed.inject(ApiClient).get(path));
    http.expectOne(`/api${path}`).flush(null, { status, statusText: 'Error' });
    await expect(call).rejects.toMatchObject({ status });
  };

  it('signs the user out and opens login on 401', async () => {
    await fail('/campaigns', 401);
    expect(auth.me()).toBeNull();
    expect(navigate).toHaveBeenCalledExactlyOnceWith('/auth/login');
  });

  it("also covers URLs that only start like '/me'", async () => {
    await fail('/me/profile', 401);
    expect(navigate).toHaveBeenCalledExactlyOnceWith('/auth/login');
  });

  it.each([403, 404, 500])('ignores %i', async (status) => {
    await fail('/campaigns', status);
    expect(auth.me()).toEqual(fakeMe());
    expect(navigate).not.toHaveBeenCalled();
  });

  it.each(['/auth/login', '/me'])('leaves a 401 from %s to its caller', async (path) => {
    await fail(path, 401);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('lets successful responses through', async () => {
    const call = firstValueFrom(TestBed.inject(ApiClient).get('/campaigns'));
    http.expectOne('/api/campaigns').flush([]);
    expect(await call).toEqual([]);
    expect(navigate).not.toHaveBeenCalled();
  });
});
