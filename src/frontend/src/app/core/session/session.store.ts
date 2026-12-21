import { DOCUMENT, Injectable, computed, effect, inject, signal } from '@angular/core';
import { RoleType } from '../api/models';
import { AuthService } from '../auth/auth.service';

export type Theme = 'light' | 'dark';

/** Preferences kept in localStorage. Never put the auth token here. */
@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly auth = inject(AuthService);
  private readonly root = inject(DOCUMENT).documentElement;

  private readonly themeState = signal<Theme>(
    localStorage.getItem('theme') === 'dark' ? 'dark' : 'light',
  );
  private readonly storedRole = signal(localStorage.getItem('activeRole'));
  private readonly campaignIdState = signal(localStorage.getItem('campaignId'));
  private readonly sidebarCollapsedState = signal(
    localStorage.getItem('sidebarCollapsed') === 'true',
  );

  readonly theme = this.themeState.asReadonly();

  /** The roles the user can switch between. */
  readonly availableRoles = computed<RoleType[]>(
    () =>
      this.auth
        .me()
        ?.roles.filter((r) => r.isActive)
        .map((r) => r.role) ?? [],
  );

  /** The chosen role while the user still has it, otherwise their first one. Null without roles. */
  readonly activeRole = computed<RoleType | null>(() => {
    const roles = this.availableRoles();
    return roles.find((role) => role === this.storedRole()) ?? roles[0] ?? null;
  });

  readonly campaignId = this.campaignIdState.asReadonly();

  /** Only for wide screens. On small ones the sidebar is a drawer that starts closed. */
  readonly sidebarCollapsed = this.sidebarCollapsedState.asReadonly();

  constructor() {
    effect(() => this.root.classList.toggle('dark', this.theme() === 'dark'));
  }

  setTheme(theme: Theme): void {
    localStorage.setItem('theme', theme);
    this.themeState.set(theme);
  }

  setActiveRole(role: RoleType): void {
    localStorage.setItem('activeRole', role);
    this.storedRole.set(role);
  }

  setCampaignId(id: string): void {
    localStorage.setItem('campaignId', id);
    this.campaignIdState.set(id);
  }

  setSidebarCollapsed(collapsed: boolean): void {
    localStorage.setItem('sidebarCollapsed', String(collapsed));
    this.sidebarCollapsedState.set(collapsed);
  }
}
