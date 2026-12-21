import { Route, Routes } from '@angular/router';
import { Permission } from './core/api/models';
import { authGuard, homeGuard, onboardingGuard, permissionGuard } from './core/auth/guards';

/** A screen that isn't built yet. Its task replaces the call with a route that loads the page. */
const placeholder = (path: string, title: string, permission?: Permission): Route => ({
  path,
  title,
  canActivate: permission ? [permissionGuard(permission)] : [],
  loadComponent: () => import('./placeholder-page/placeholder-page').then((m) => m.PlaceholderPage),
});

export const routes: Routes = [
  { path: '', pathMatch: 'full', canActivate: [homeGuard], children: [] },
  {
    path: 'auth',
    children: [
      placeholder('login', 'Вхід'),
      placeholder('register', 'Реєстрація'),
      placeholder('verify-email', 'Підтвердження пошти'),
      { path: '**', redirectTo: 'login' },
    ],
  },
  { ...placeholder('onboarding', 'Заповнення профілю'), canActivate: [authGuard] },
  {
    path: 'ui-kit',
    title: 'UI kit',
    loadComponent: () => import('./ui-kit/ui-kit').then((m) => m.UiKit),
  },
  {
    path: '',
    canActivate: [onboardingGuard],
    loadComponent: () => import('./layout/shell/shell').then((m) => m.Shell),
    // The permissions match the sidebar's: see core/navigation/navigation.ts.
    children: [
      placeholder('s/assignment', 'Мій розподіл', 'student:preferences'),
      placeholder('s/search', 'Пошук керівника', 'student:preferences'),
      placeholder('s/preferences', 'Пріоритети', 'student:preferences'),
      placeholder('s/topic', 'Тема та заява', 'student:topics'),
      placeholder('v/quota', 'Квота та інвайти', 'supervisor:quota'),
      placeholder('v/applications', 'Заявки студентів', 'supervisor:applications'),
      placeholder('v/students', 'Студенти та теми', 'supervisor:applications'),
      placeholder('a/dashboard', 'Дашборд', 'campaigns:manage'),
      placeholder('a/campaign', 'Кампанія та етапи', 'campaigns:manage'),
      placeholder('a/verification', 'Верифікація керівників', 'supervisors:verify'),
      placeholder('a/structure', 'Кафедри та програми', 'structure:manage'),
      placeholder('a/audit', 'Системний журнал', 'audit:read'),
      placeholder('profile', 'Профіль та інтереси'),
    ],
  },
  { path: '**', redirectTo: '' },
];
