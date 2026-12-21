import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { CanActivateFn, Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { MeResponse } from '../api/models';
import { fakeMe } from '../testing/me';
import { AuthService } from './auth.service';
import { authGuard, onboardingGuard, permissionGuard } from './guards';

@Component({ template: '' })
class Page {}

describe('guards', () => {
  const ensureMe = vi.fn<AuthService['ensureMe']>();

  /** Opens a page behind the guards and returns the URL the user ends up on. */
  const open = async (me: MeResponse | null, ...canActivate: CanActivateFn[]) => {
    ensureMe.mockReturnValue(of(me));
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: { ensureMe } },
        provideRouter([
          { path: '', pathMatch: 'full', component: Page },
          { path: 'auth/login', component: Page },
          { path: 'onboarding', component: Page },
          { path: 'guarded', component: Page, canActivate },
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

  it('uses the first failing guard when they are combined', async () => {
    const all = [authGuard, onboardingGuard, permissionGuard('audit:read')];
    expect(await open(newcomer, ...all)).toBe('/onboarding');
  });
});
