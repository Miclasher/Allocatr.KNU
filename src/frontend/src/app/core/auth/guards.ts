import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { MeResponse, Permission } from '../api/models';
import { Navigation } from '../navigation/navigation';
import { AuthService } from './auth.service';

/** Signed-in users only; everyone else goes to the login page. */
export const authGuard: CanActivateFn = () => checkMe(() => null);

/** Users who finished onboarding. Don't put it on `/onboarding` itself: that would loop. */
export const onboardingGuard: CanActivateFn = () =>
  checkMe((me) => (me.onboardingCompleted ? null : '/onboarding'));

/** Users with the permission; others go to the home page. */
export const permissionGuard = (permission: Permission): CanActivateFn => {
  return () => checkMe((me) => (me.permissions.includes(permission) ? null : '/'));
};

/** For the `/` route, which has no page of its own: sends the user to their role's first screen. */
export const homeGuard: CanActivateFn = () => {
  const navigation = inject(Navigation);
  return checkMe((me) => (me.onboardingCompleted ? navigation.homeUrl() : '/onboarding'));
};

/** Angular runs a route's guards together, so each one handles the signed-out user itself. */
function checkMe(redirectFor: (me: MeResponse) => string | null) {
  const router = inject(Router);

  return inject(AuthService)
    .ensureMe()
    .pipe(
      map((me) => {
        const url = me ? redirectFor(me) : '/auth/login';
        return url === null || router.parseUrl(url);
      }),
    );
}
