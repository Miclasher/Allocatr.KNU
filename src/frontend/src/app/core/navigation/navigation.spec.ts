import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MeResponse, Permission, RoleType } from '../api/models';
import { AuthService } from '../auth/auth.service';
import { SessionStore } from '../session/session.store';
import { fakeMe, fakeMeWithRoles } from '../testing/me';
import { Navigation } from './navigation';

describe('Navigation', () => {
  const create = (user: MeResponse | null) => {
    const me = signal(user);
    const hasPermission = (p: Permission) => me()?.permissions.includes(p) ?? false;
    TestBed.configureTestingModule({
      providers: [{ provide: AuthService, useValue: { me, hasPermission } }],
    });
    return TestBed.inject(Navigation);
  };
  const paths = (navigation: Navigation) => navigation.section().items.map((i) => i.path);
  const activeRole = () => TestBed.inject(SessionStore).activeRole();

  afterEach(() => localStorage.clear());

  it.each<[RoleType, string, string[]]>([
    [
      'STUDENT',
      'Студент',
      ['/s/assignment', '/s/search', '/s/preferences', '/s/topic', '/profile'],
    ],
    ['SUPERVISOR', 'Науковий керівник', ['/v/quota', '/v/applications', '/v/students', '/profile']],
    [
      'ADMIN',
      'Адміністрування',
      ['/a/dashboard', '/a/campaign', '/a/verification', '/a/structure', '/a/audit'],
    ],
  ])('lists every screen of a %s and opens the first', (role, title, expected) => {
    const navigation = create(fakeMeWithRoles(role));
    expect(navigation.section().title).toBe(title);
    expect(paths(navigation)).toEqual(expected);
    expect(navigation.homeUrl()).toBe(expected[0]);
  });

  it('hides the screens an admin has no permission for', () => {
    const navigation = create({ ...fakeMeWithRoles('ADMIN'), permissions: ['audit:read'] });
    expect(paths(navigation)).toEqual(['/a/audit']);
    expect(navigation.homeUrl()).toBe('/a/audit');
  });

  it.each([
    ['an unverified supervisor', { ...fakeMeWithRoles('SUPERVISOR'), permissions: [] }],
    ['an admin without a screen', { ...fakeMeWithRoles('ADMIN'), permissions: [] }],
    ['a user without roles', fakeMe({ roles: [], permissions: ['profile:manage'] })],
    ['a signed-out user', null],
  ])('leaves only the profile to %s', (_, me) => {
    const navigation = create(me);
    expect(paths(navigation)).toEqual(['/profile']);
    expect(navigation.homeUrl()).toBe('/profile');
  });

  describe('followUrl', () => {
    it('activates the role that owns the screen', () => {
      const navigation = create(fakeMeWithRoles('STUDENT', 'ADMIN'));
      navigation.followUrl('/a/audit?outcome=DENIED');
      expect(activeRole()).toBe('ADMIN');
    });

    it.each(['/profile', '/v/quota', '/another/path', '/'])('keeps the role on %s', (url) => {
      const navigation = create(fakeMeWithRoles('STUDENT', 'ADMIN'));
      navigation.followUrl(url);
      expect(activeRole()).toBe('STUDENT');
      expect(localStorage.getItem('activeRole')).toBeNull();
    });
  });
});
