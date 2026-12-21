import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { provideSpartanHlm } from '@spartan-ng/helm/utils';
import { CampaignContext } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { CampaignContextService } from '../../core/campaign/campaign-context.service';
import { fakeCampaign } from '../../core/testing/campaign';
import { Header } from './header';

@Component({ template: '' })
class Page {}

describe('Header', () => {
  const campaign = signal<CampaignContext | null | undefined>(undefined);
  let fixture: ComponentFixture<Header>;
  let header: HTMLElement;

  beforeEach(async () => {
    campaign.set(undefined);
    TestBed.configureTestingModule({
      providers: [
        provideSpartanHlm(),
        provideRouter([
          { path: 'a', title: 'Дашборд', component: Page },
          { path: 'b', children: [{ path: 'c', title: 'Пріоритети', component: Page }] },
          { path: 'untitled', component: Page },
        ]),
        { provide: AuthService, useValue: { me: signal(null) } },
        { provide: CampaignContextService, useValue: { current: campaign } },
      ],
    });
    await TestBed.inject(Router).navigateByUrl('/a');
    fixture = TestBed.createComponent(Header);
    header = fixture.nativeElement;
    await fixture.whenStable();
  });

  afterEach(() => {
    localStorage.clear();
    document.documentElement.classList.remove('dark');
  });

  const breadcrumb = () =>
    header.querySelector('[data-testid="breadcrumb"]')?.textContent?.replace(/\s+/g, ' ').trim();
  const byLabel = (label: string) => header.querySelector<HTMLElement>(`[aria-label="${label}"]`)!;
  const click = async (element: HTMLElement) => {
    element.click();
    await fixture.whenStable();
  };

  it('shows the page title and follows the navigation', async () => {
    expect(breadcrumb()).toBe('Дашборд');

    await TestBed.inject(Router).navigateByUrl('/b/c');
    await fixture.whenStable();
    expect(breadcrumb()).toBe('Пріоритети');

    await TestBed.inject(Router).navigateByUrl('/untitled');
    await fixture.whenStable();
    expect(breadcrumb()).toBe('');
  });

  it('puts the campaign before the page title once it is loaded', async () => {
    campaign.set(fakeCampaign({ title: 'Курсові 2026/27' }));
    await fixture.whenStable();
    expect(breadcrumb()).toBe('Курсові 2026/27Дашборд');
  });

  it('toggles the theme', async () => {
    const root = document.documentElement;

    await click(byLabel('Увімкнути темну тему'));
    expect(root.classList.contains('dark')).toBe(true);
    expect(localStorage.getItem('theme')).toBe('dark');

    await click(byLabel('Увімкнути світлу тему'));
    expect(root.classList.contains('dark')).toBe(false);
    expect(localStorage.getItem('theme')).toBe('light');
  });

  it('toggles the wide-screen sidebar', async () => {
    const toggle = byLabel('Бічна панель');
    expect(toggle.getAttribute('aria-expanded')).toBe('true');

    await click(toggle);
    expect(toggle.getAttribute('aria-expanded')).toBe('false');
    expect(localStorage.getItem('sidebarCollapsed')).toBe('true');

    await click(toggle);
    expect(toggle.getAttribute('aria-expanded')).toBe('true');
  });

  it('asks for the small-screen menu', async () => {
    const asked = vi.fn();
    fixture.componentInstance.openMenu.subscribe(asked);
    await click(byLabel('Відкрити меню'));
    expect(asked).toHaveBeenCalledOnce();
  });

  it('marks the search and the notifications as not available yet', () => {
    const disabled = [...header.querySelectorAll('[aria-disabled="true"]')];
    expect(disabled).toHaveLength(2);
    expect(disabled[0].textContent).toContain('Перейти до…');
    expect(disabled[1].getAttribute('aria-label')).toBe('Сповіщення');
  });
});
