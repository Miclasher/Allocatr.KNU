import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: 'ui-kit',
    title: 'UI kit · AllocatR.KNU',
    loadComponent: () => import('./ui-kit/ui-kit').then((m) => m.UiKit),
  },
  // Until the app shell (FE-3) adds the real home page.
  { path: '', pathMatch: 'full', redirectTo: 'ui-kit' },
];
