import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { CampaignContext, MeResponse, Permission, RoleType } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { CampaignContextService } from '../../core/campaign/campaign-context.service';
import { NavBadges } from '../../core/navigation/nav-badges';
import { fakeCampaign } from '../../core/testing/campaign';
import { fakeMe, fakeMeWithRoles } from '../../core/testing/me';
import { Sidebar } from './sidebar';

describe('Sidebar', () => {
  const campaign = signal<CampaignContext | null | undefined>(undefined);
  let fixture: ComponentFixture<Sidebar>;
  let sidebar: HTMLElement;

  const create = async (user: MeResponse | null) => {
    const me = signal(user);
    const hasPermission = (p: Permission) => me()?.permissions.includes(p) ?? false;
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { me, hasPermission } },
        { provide: CampaignContextService, useValue: { current: campaign } },
      ],
    });
    fixture = TestBed.createComponent(Sidebar);
    sidebar = fixture.nativeElement;
    await fixture.whenStable();
  };

  const text = (selector: string) =>
    sidebar.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim();
  const links = () => [...sidebar.querySelectorAll('nav a')].map((a) => a.getAttribute('href'));
  const roleButtons = () => [
    ...sidebar.querySelectorAll<HTMLButtonElement>('[aria-label="Активний профіль"] button'),
  ];

  beforeEach(() => campaign.set(undefined));
  afterEach(() => localStorage.clear());

  it('lists the screens the user can open', async () => {
    await create({
      ...fakeMeWithRoles('ADMIN'),
      permissions: ['supervisors:verify', 'audit:read'],
    });
    expect(text('nav h2')).toBe('Адміністрування');
    expect(links()).toEqual(['/a/verification', '/a/audit']);
  });

  it('shows each kind of badge next to its item', async () => {
    await create(fakeMeWithRoles('STUDENT'));
    const badges = TestBed.inject(NavBadges);
    badges.set('/s/assignment', { kind: 'count', text: '1' });
    badges.set('/s/preferences', { kind: 'quota', text: '3/5' });
    badges.set('/s/topic', { kind: 'locked', text: 'Ще недоступно' });
    await fixture.whenStable();

    const badge = (path: string) => text(`nav a[href="${path}"] > span`);
    expect(badge('/s/assignment')).toBe('1');
    expect(badge('/s/preferences')).toBe('3/5');
    expect(badge('/s/topic')).toBe('Ще недоступно');
    expect(badge('/s/search')).toBeUndefined();
  });

  it('shows the campaign once it is loaded', async () => {
    await create(fakeMeWithRoles('STUDENT'));
    expect(sidebar.querySelector('[data-testid="campaign"]')).toBeNull();

    const faculty = { id: 'f2', code: 'MMF', shortName: 'ММФ', nameUa: 'Механіко-математичний' };
    campaign.set(fakeCampaign({ title: 'Курсові 2026/27', targetStudyYear: 3, faculty }));
    await fixture.whenStable();
    expect(text('[data-testid="campaign"]')).toBe('Курсові 2026/27ММФ · 3 курс');
    expect(sidebar.querySelector('[title="Механіко-математичний"]')).not.toBeNull();
  });

  describe('user card', () => {
    it('is hidden without a user', async () => {
      await create(null);
      expect(sidebar.querySelector('[data-testid="user-card"]')).toBeNull();
    });

    it('only offers the active roles from /me', async () => {
      const me = fakeMeWithRoles('STUDENT', 'SUPERVISOR', 'ADMIN');
      me.roles[0].isActive = false;
      await create(me);
      expect(roleButtons().map((b) => b.textContent?.trim())).toEqual(['Керівник', 'Адмін']);
      expect(roleButtons().map((b) => b.getAttribute('aria-pressed'))).toEqual(['true', 'false']);
    });

    it('shows the email and no switcher without roles', async () => {
      await create(fakeMe({ roles: [] }));
      expect(roleButtons()).toEqual([]);
      expect(text('[data-testid="user-card"] [title]')).toBe('student@student.knu.ua');
    });

    it('switches the role and opens its first screen', async () => {
      await create(fakeMeWithRoles('STUDENT', 'ADMIN'));
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

      roleButtons()[1].click();
      await fixture.whenStable();

      expect(navigate).toHaveBeenCalledWith('/a/dashboard');
      expect(text('nav h2')).toBe('Адміністрування');
      expect(roleButtons().map((b) => b.getAttribute('aria-pressed'))).toEqual(['false', 'true']);
    });

    const student = {
      studentId: 's1',
      group: { id: 'g1', code: 'КН-41' },
      program: { id: 'p1', code: 'F3', name: 'Комп’ютерні науки' },
      studentCardNumber: '1',
    };
    const supervisor = {
      supervisorId: 'v1',
      position: 'Доцент',
      departments: [{ id: 'd1', code: 'IPS', shortName: 'ІПС', nameUa: 'ІПС' }],
      verificationStatus: 'VERIFIED' as const,
    };
    const scope = { id: 'f1', kind: 'FACULTY' as const, name: 'ФКНК' };

    it.each<[string, RoleType, Partial<MeResponse>]>([
      ['Студент · КН-41', 'STUDENT', { student }],
      ['Студент', 'STUDENT', {}],
      ['Доцент · каф. ІПС', 'SUPERVISOR', { supervisor }],
      ['Доцент', 'SUPERVISOR', { supervisor: { ...supervisor, departments: [] } }],
      ['Керівник', 'SUPERVISOR', {}],
      ['Адміністратор · ФКНК', 'ADMIN', { admin: { scope } }],
      ['Адміністратор', 'ADMIN', { admin: {} }],
    ])('describes the user as "%s"', async (expected, role, details) => {
      await create({ ...fakeMeWithRoles(role), ...details });
      expect(text('[data-testid="user-card"] [title]')).toBe(expected);
      expect(text('[data-testid="user-card"]')).toContain('Тарас Бондар');
    });
  });
});
