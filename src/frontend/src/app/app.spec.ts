import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { App } from './app';
import { routes } from './app.routes';

describe('App', () => {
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
