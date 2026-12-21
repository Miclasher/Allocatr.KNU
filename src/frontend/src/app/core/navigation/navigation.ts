import { Injectable, computed, inject } from '@angular/core';
import { Permission, RoleType } from '../api/models';
import { AuthService } from '../auth/auth.service';
import { SessionStore } from '../session/session.store';

export interface NavItem {
  path: string;
  label: string;
  /** Name of the icon that the sidebar registers. */
  icon: string;
  /** Also guards the route. Items without it are open to every onboarded user. */
  permission?: Permission;
}

export interface NavSection {
  title: string;
  /** URL prefix of the role's own screens. */
  area: string;
  items: NavItem[];
}

const profile: NavItem = {
  path: '/profile',
  label: 'Профіль та інтереси',
  icon: 'lucideUserRound',
};

export const navSections: Readonly<Record<RoleType, NavSection>> = {
  STUDENT: {
    title: 'Студент',
    area: '/s/',
    items: [
      {
        path: '/s/assignment',
        label: 'Мій розподіл',
        icon: 'lucideHouse',
        permission: 'student:preferences',
      },
      {
        path: '/s/search',
        label: 'Пошук керівника',
        icon: 'lucideSparkles',
        permission: 'student:preferences',
      },
      {
        path: '/s/preferences',
        label: 'Пріоритети',
        icon: 'lucideListOrdered',
        permission: 'student:preferences',
      },
      {
        path: '/s/topic',
        label: 'Тема та заява',
        icon: 'lucideFileText',
        permission: 'student:topics',
      },
      profile,
    ],
  },
  SUPERVISOR: {
    title: 'Науковий керівник',
    area: '/v/',
    items: [
      {
        path: '/v/quota',
        label: 'Квота та інвайти',
        icon: 'lucideSend',
        permission: 'supervisor:quota',
      },
      {
        path: '/v/applications',
        label: 'Заявки студентів',
        icon: 'lucideInbox',
        permission: 'supervisor:applications',
      },
      {
        path: '/v/students',
        label: 'Студенти та теми',
        icon: 'lucideUsers',
        permission: 'supervisor:applications',
      },
      profile,
    ],
  },
  ADMIN: {
    title: 'Адміністрування',
    area: '/a/',
    items: [
      {
        path: '/a/dashboard',
        label: 'Дашборд',
        icon: 'lucideGauge',
        permission: 'campaigns:manage',
      },
      {
        path: '/a/campaign',
        label: 'Кампанія та етапи',
        icon: 'lucideCalendar',
        permission: 'campaigns:manage',
      },
      {
        path: '/a/verification',
        label: 'Верифікація',
        icon: 'lucideShieldCheck',
        permission: 'supervisors:verify',
      },
      {
        path: '/a/structure',
        label: 'Кафедри та програми',
        icon: 'lucideBuilding2',
        permission: 'structure:manage',
      },
      {
        path: '/a/audit',
        label: 'Системний журнал',
        icon: 'lucideLogs',
        permission: 'audit:read',
      },
    ],
  },
};

/** What the signed-in user can open in their active role. */
@Injectable({ providedIn: 'root' })
export class Navigation {
  private readonly auth = inject(AuthService);
  private readonly session = inject(SessionStore);

  /** The active role's section. Users without a role, e.g. unverified supervisors, get the profile. */
  readonly section = computed<Pick<NavSection, 'title' | 'items'>>(() => {
    const role = this.session.activeRole();
    if (role === null) {
      return { title: 'Акаунт', items: [profile] };
    }
    const { title, items } = navSections[role];
    const allowed = items.filter((i) => !i.permission || this.auth.hasPermission(i.permission));
    return { title, items: allowed.length > 0 ? allowed : [profile] };
  });

  /** The first screen of the active role. The user can always open it, so `/` never loops. */
  readonly homeUrl = computed(() => this.section().items[0].path);

  /** Makes the role that owns the URL active, e.g. after opening a link to another role's screen. */
  followUrl(url: string): void {
    const role = this.session.availableRoles().find((r) => url.startsWith(navSections[r].area));
    if (role && role !== this.session.activeRole()) {
      this.session.setActiveRole(role);
    }
  }
}
