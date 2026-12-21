import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { App } from './app';
import { appConfig } from './app.config';
import { routes } from './app.routes';
import { ApiClient } from './core/api/api-client';

describe('App', () => {
  it('opens login when an API call returns 401', async () => {
    TestBed.configureTestingModule({
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    const call = firstValueFrom(TestBed.inject(ApiClient).get('/campaigns'));
    TestBed.inject(HttpTestingController)
      .expectOne('/api/campaigns')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(call).rejects.toMatchObject({ status: 401 });
    expect(navigate).toHaveBeenCalledWith('/auth/login');
  });

  afterEach(() => {
    localStorage.clear();
    document.documentElement.classList.remove('dark');
  });

  it('applies the stored theme', async () => {
    localStorage.setItem('theme', 'dark');
    TestBed.configureTestingModule({ providers: [provideRouter([])] });

    await TestBed.createComponent(App).whenStable();

    expect(document.documentElement.classList.contains('dark')).toBe(true);
  });

  it('renders the demo page at the root URL', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
    const fixture = TestBed.createComponent(App);

    await TestBed.inject(Router).navigateByUrl('/');
    await fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/ui-kit');
    expect((fixture.nativeElement as HTMLElement).querySelector('app-ui-kit')).not.toBeNull();
  });
});
