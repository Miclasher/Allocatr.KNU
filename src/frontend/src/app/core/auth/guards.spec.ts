import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { CanActivateFn, Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { MeResponse, Permission } from '../api/models';
import { fakeMe, fakeMeWithRoles } from '../testing/me';
import { AuthService } from './auth.service';
import { authGuard, homeGuard, onboardingGuard, permissionGuard } from './guards';

@Component({ template: '' })
class Page {}

describe('guards', () => {
  const ensureMe = vi.fn<AuthService['ensureMe']>();
  const current = signal<MeResponse | null>(null);
  const hasPermission = (p: Permission) => current()?.permissions.includes(p) ?? false;

  /** Opens a page behind the guards and returns the URL the user ends up on. */
  const open = async (me: MeResponse | null, ...canActivate: CanActivateFn[]) => {
    ensureMe.mockReturnValue(of(me));
    current.set(me);
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: { ensureMe, me: current, hasPermission } },
        provideRouter([
          { path: '', pathMatch: 'full', component: Page },
          { path: 'auth/login', component: Page },
          { path: 'onboarding', component: Page },
          { path: 'guarded', component: Page, canActivate },
          { path: '**', component: Page },
        ]),
      ],
    });
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/guarded');
    return router.url;
  };

  const newcomer = fakeMe({ onboardingCompleted: false, status: 'ONBOARDING' });

  describe('authGuard', () => {
    it('lets a signed-in user in', async () => {
      expect(await open(fakeMe(), authGuard)).toBe('/guarded');
    });

    it('lets a user who is still onboarding in', async () => {
      expect(await open(newcomer, authGuard)).toBe('/guarded');
    });

    it('sends a signed-out user to login', async () => {
      expect(await open(null, authGuard)).toBe('/auth/login');
    });

    it('fails the navigation when the user cannot be loaded', async () => {
      await open(fakeMe());
      ensureMe.mockReturnValue(throwError(() => new Error('offline')));
      const router = TestBed.inject(Router);
      router.resetConfig([{ path: 'guarded-2', component: Page, canActivate: [authGuard] }]);

      await expect(router.navigateByUrl('/guarded-2')).rejects.toThrow('offline');
      expect(router.url).toBe('/guarded');
    });
  });

  describe('onboardingGuard', () => {
    it('lets an onboarded user in', async () => {
      expect(await open(fakeMe(), onboardingGuard)).toBe('/guarded');
    });

    it('sends a newcomer to onboarding', async () => {
      expect(await open(newcomer, onboardingGuard)).toBe('/onboarding');
    });

    it('sends a signed-out user to login', async () => {
      expect(await open(null, onboardingGuard)).toBe('/auth/login');
    });
  });

  describe('permissionGuard', () => {
    it('lets a user with the permission in', async () => {
      expect(await open(fakeMe(), permissionGuard('student:preferences'))).toBe('/guarded');
    });

    it('sends a user without the permission home', async () => {
      expect(await open(fakeMe(), permissionGuard('audit:read'))).toBe('/');
    });

    it('sends a user with no permissions home', async () => {
      const me = fakeMe({ permissions: [] });
      expect(await open(me, permissionGuard('student:preferences'))).toBe('/');
    });

    it('sends a signed-out user to login', async () => {
      expect(await open(null, permissionGuard('audit:read'))).toBe('/auth/login');
    });
  });

  describe('homeGuard', () => {
    afterEach(() => localStorage.clear());

    it("sends the user to their first role's home", async () => {
      expect(await open(fakeMeWithRoles('SUPERVISOR', 'ADMIN'), homeGuard)).toBe('/v/quota');
    });

    it('sends the user to the home of the role they chose', async () => {
      localStorage.setItem('activeRole', 'ADMIN');
      expect(await open(fakeMeWithRoles('SUPERVISOR', 'ADMIN'), homeGuard)).toBe('/a/dashboard');
    });

    it('sends a user without a role to the profile', async () => {
      expect(await open(fakeMe({ roles: [], permissions: [] }), homeGuard)).toBe('/profile');
    });

    it('sends a newcomer to onboarding', async () => {
      expect(await open(newcomer, homeGuard)).toBe('/onboarding');
    });

    it('sends a signed-out user to login', async () => {
      expect(await open(null, homeGuard)).toBe('/auth/login');
    });
  });

  it('uses the first failing guard when they are combined', async () => {
    const all = [authGuard, onboardingGuard, permissionGuard('audit:read')];
    expect(await open(newcomer, ...all)).toBe('/onboarding');
  });
});
