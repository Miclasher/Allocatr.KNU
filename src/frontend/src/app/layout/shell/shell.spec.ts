import { HttpErrorResponse } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { App } from '../../app';
import { appConfig } from '../../app.config';
import { CampaignContext, MeResponse, RoleType } from '../../core/api/models';
import { navSections } from '../../core/navigation/navigation';
import { fakeCampaign, fakeStage } from '../../core/testing/campaign';
import { fakeMe, fakeMeWithRoles } from '../../core/testing/me';

/** Runs the real app (routes, guards, shell) against a mocked API. */
describe('app shell', () => {
  let fixture: ComponentFixture<App>;
  let page: HTMLElement;
  let http: HttpTestingController;
  let router: Router;

  const settle = () => fixture.whenStable();

  /** Opens the URL as the user; null is a signed-out one. */
  const open = async (
    url: string,
    me: MeResponse | null,
    campaign: CampaignContext | null | HttpErrorResponse = null,
  ) => {
    TestBed.configureTestingModule({
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    fixture = TestBed.createComponent(App);
    page = fixture.nativeElement;

    const navigated = router.navigateByUrl(url);
    await vi.waitFor(() =>
      http
        .expectOne('/api/me')
        .flush(me, me ? undefined : { status: 401, statusText: 'Unauthorized' }),
    );
    await navigated;
    http.match('/api/campaigns/current').forEach((request) => answer(request, campaign));
    await settle();
  };

  const answer = (
    request: ReturnType<HttpTestingController['expectOne']>,
    campaign: CampaignContext | null | HttpErrorResponse,
  ) =>
    campaign instanceof HttpErrorResponse
      ? request.flush(null, { status: campaign.status, statusText: 'Error' })
      : request.flush(campaign);

  const failure = (status: number) => new HttpErrorResponse({ status });
  const text = (selector: string) =>
    page.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim();
  const byLabel = (label: string) => page.querySelector<HTMLElement>(`[aria-label="${label}"]`)!;
  const links = () => [...page.querySelectorAll<HTMLAnchorElement>('nav a')];
  const roleButtons = () => [
    ...byLabel('Активний профіль').querySelectorAll<HTMLButtonElement>('button'),
  ];
  const click = async (element: HTMLElement) => {
    element.click();
    await settle();
  };

  afterEach(() => {
    localStorage.clear();
    document.documentElement.classList.remove('dark');
  });

  describe('access', () => {
    it.each<[string, MeResponse | null, string]>([
      ['/', null, '/auth/login'],
      ['/profile', null, '/auth/login'],
      ['/onboarding', null, '/auth/login'],
      ['/', fakeMe({ onboardingCompleted: false }), '/onboarding'],
      ['/profile', fakeMe({ onboardingCompleted: false }), '/onboarding'],
      ['/', fakeMeWithRoles('STUDENT'), '/s/assignment'],
      ['/', fakeMeWithRoles('SUPERVISOR'), '/v/quota'],
      ['/', fakeMeWithRoles('ADMIN'), '/a/dashboard'],
      ['/', { ...fakeMeWithRoles('SUPERVISOR'), permissions: ['profile:manage'] }, '/profile'],
      ['/', fakeMe({ roles: [], permissions: ['profile:manage'] }), '/profile'],
      ['/a/audit', fakeMeWithRoles('STUDENT'), '/s/assignment'],
      ['/no/such/page', fakeMeWithRoles('STUDENT'), '/s/assignment'],
    ])('opens %s (case %#)', async (url, me, expected) => {
      await open(url, me);
      expect(router.url).toBe(expected);
    });

    it.each(['/auth/login', '/auth/register', '/auth/verify-email'])(
      'shows %s without the shell or a call to the API',
      async (url) => {
        TestBed.configureTestingModule({
          providers: [...appConfig.providers, provideHttpClientTesting()],
        });
        fixture = TestBed.createComponent(App);
        await TestBed.inject(Router).navigateByUrl(url);
        await settle();
        page = fixture.nativeElement;
        expect(TestBed.inject(Router).url).toBe(url);
        expect(page.querySelector('h1')).not.toBeNull();
        expect(page.querySelector('app-shell')).toBeNull();
        TestBed.inject(HttpTestingController).verify();
      },
    );
  });

  describe('permissions', () => {
    // The routes and the sidebar declare them separately. A mismatch could make "/" loop.
    const screens = Object.entries(navSections).flatMap(([role, { items }]) =>
      items.flatMap(({ path, permission }) =>
        permission ? [{ role: role as RoleType, path, permission }] : [],
      ),
    );

    it.each(screens)('$path opens with $permission alone', async ({ role, path, permission }) => {
      await open(path, { ...fakeMeWithRoles(role), permissions: [permission] });
      expect(router.url).toBe(path);
    });

    it.each(screens)('$path is closed without $permission', async ({ role, path, permission }) => {
      const me = fakeMeWithRoles(role);
      await open(path, { ...me, permissions: me.permissions.filter((p) => p !== permission) });
      expect(router.url).not.toBe(path);
    });
  });

  describe('navigation', () => {
    it.each<RoleType>(['STUDENT', 'SUPERVISOR', 'ADMIN'])(
      'opens every screen of a %s from the sidebar',
      async (role) => {
        await open('/', fakeMeWithRoles(role));
        const { title, items } = navSections[role];
        expect(text('nav h2')).toBe(title);
        expect(links().map((a) => a.textContent?.trim())).toEqual(items.map((i) => i.label));

        for (const [index, item] of items.entries()) {
          await click(links()[index]);
          await vi.waitFor(() => expect(router.url).toBe(item.path));
          await settle();

          const current = page.querySelectorAll('nav [aria-current="page"]');
          expect([...current].map((a) => a.textContent?.trim())).toEqual([item.label]);
          const heading = text('main h1')!;
          expect(heading).toContain(item.label);
          expect(text('[data-testid="breadcrumb"]')).toBe(heading);
          expect(document.title).toBe(`${heading} · AllocatR.KNU`);
        }
      },
    );

    it('moves the focus to the content with the skip button', async () => {
      await open('/', fakeMeWithRoles('STUDENT'));
      const skip = page.querySelector<HTMLButtonElement>('app-shell > button')!;
      expect(skip.textContent?.trim()).toBe('Перейти до вмісту');
      document.body.append(page);
      skip.click();
      expect(document.activeElement).toBe(page.querySelector('main'));
    });
  });

  describe('user card', () => {
    it('switches the role and opens its first screen', async () => {
      await open('/s/search', fakeMeWithRoles('STUDENT', 'ADMIN'));
      await click(roleButtons()[1]);
      await vi.waitFor(() => expect(router.url).toBe('/a/dashboard'));
      await settle();

      expect(text('nav h2')).toBe('Адміністрування');
      expect(roleButtons()[1].getAttribute('aria-pressed')).toBe('true');
      expect(localStorage.getItem('activeRole')).toBe('ADMIN');
    });

    it("follows a link to another role's screen", async () => {
      await open('/a/audit', fakeMeWithRoles('STUDENT', 'ADMIN'));
      expect(router.url).toBe('/a/audit');
      expect(text('nav h2')).toBe('Адміністрування');
    });
  });

  describe('campaign', () => {
    it('shows the campaign and its stages', async () => {
      await open('/', fakeMeWithRoles('STUDENT'), fakeCampaign({ stages: [fakeStage()] }));
      expect(text('[data-testid="campaign"]')).toBe('Бакалаврські роботи 2026/27ФКНК · 4 курс');
      expect(text('[data-testid="breadcrumb"]')).toBe('Бакалаврські роботи 2026/27Мій розподіл');
      expect(text('app-stage-strip')).toContain('Зараз: Пріоритети');
    });

    it('has no strip when the campaign has no stages', async () => {
      await open('/', fakeMeWithRoles('ADMIN'), fakeCampaign());
      expect(page.querySelector('[data-testid="campaign"]')).not.toBeNull();
      expect(page.querySelector('app-stage-strip')).toBeNull();
    });

    it.each([
      ['none (204)', null],
      ['not found', failure(404)],
    ])('leaves the campaign out when there is %s', async (_, campaign) => {
      await open('/', fakeMeWithRoles('STUDENT'), campaign);
      expect(page.querySelector('[data-testid="campaign"]')).toBeNull();
      expect(page.querySelector('app-stage-strip')).toBeNull();
      expect(page.querySelector('[role="alert"]')).toBeNull();
      expect(text('main h1')).toBe('Мій розподіл');
    });

    it('offers to retry when loading fails', async () => {
      await open('/', fakeMeWithRoles('STUDENT'), failure(500));
      expect(text('[role="alert"]')).toContain('Не вдалося завантажити кампанію.');

      await click(page.querySelector<HTMLElement>('[role="alert"] button')!);
      expect(page.querySelector('[role="alert"]')).toBeNull();
      http.expectOne('/api/campaigns/current').flush(fakeCampaign({ stages: [fakeStage()] }));
      await settle();
      expect(page.querySelector('app-stage-strip')).not.toBeNull();
    });

    it('loads the campaign once, not on every screen', async () => {
      await open('/', fakeMeWithRoles('STUDENT'), fakeCampaign());
      await router.navigateByUrl('/s/search');
      await settle();
      http.verify();
    });
  });

  describe('header', () => {
    it('collapses the sidebar and remembers it', async () => {
      await open('/', fakeMeWithRoles('STUDENT'));
      const toggle = byLabel('Бічна панель');
      expect(toggle.getAttribute('aria-expanded')).toBe('true');

      await click(toggle);
      expect(page.querySelector('app-sidebar')).toBeNull();
      expect(toggle.getAttribute('aria-expanded')).toBe('false');
      expect(localStorage.getItem('sidebarCollapsed')).toBe('true');

      await click(toggle);
      expect(page.querySelector('app-sidebar')).not.toBeNull();
    });
  });

  describe('menu on small screens', () => {
    const menu = () => page.querySelector<HTMLElement>('[role="dialog"]');
    const openMenu = async () => {
      await open('/', fakeMeWithRoles('STUDENT', 'ADMIN'));
      expect(menu()).toBeNull();
      await click(byLabel('Відкрити меню'));
      expect(menu()?.querySelectorAll('nav a')).toHaveLength(5);
    };

    it('works while the wide-screen sidebar is collapsed', async () => {
      localStorage.setItem('sidebarCollapsed', 'true');
      await openMenu();
      expect(page.querySelectorAll('app-sidebar')).toHaveLength(1);
    });

    it('closes with Escape', async () => {
      await openMenu();
      document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
      await settle();
      expect(menu()).toBeNull();
    });

    it('closes with a click outside', async () => {
      await openMenu();
      await click(page.querySelector<HTMLElement>('[data-testid="menu-backdrop"]')!);
      expect(menu()).toBeNull();
    });

    it.each([
      ['another page', 1, '/s/search'],
      ['the page that is already open', 0, '/s/assignment'],
    ])('closes when the user picks %s', async (_, index, url) => {
      await openMenu();
      await click(menu()!.querySelectorAll<HTMLElement>('nav a')[index]);
      await vi.waitFor(() => expect(menu()).toBeNull());
      expect(router.url).toBe(url);
    });
  });
});
