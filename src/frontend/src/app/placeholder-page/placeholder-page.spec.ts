import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { PlaceholderPage } from './placeholder-page';

describe('PlaceholderPage', () => {
  it("shows the route's title", async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'x', title: 'Дашборд', component: PlaceholderPage }])],
    });
    const harness = await RouterTestingHarness.create('/x');
    const page = harness.routeNativeElement!;
    expect(page.querySelector('h1')?.textContent).toBe('Дашборд');
    expect(page.textContent).toContain('Ця сторінка ще в розробці.');
  });
});
