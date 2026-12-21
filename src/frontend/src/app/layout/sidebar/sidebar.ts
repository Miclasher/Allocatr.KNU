import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import {
  lucideBuilding2,
  lucideCalendar,
  lucideFileText,
  lucideGauge,
  lucideGraduationCap,
  lucideHouse,
  lucideInbox,
  lucideListOrdered,
  lucideLock,
  lucideLogs,
  lucideSend,
  lucideShieldCheck,
  lucideSparkles,
  lucideUserRound,
  lucideUsers,
} from '@ng-icons/lucide';
import { MeResponse, RoleType } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { CampaignContextService } from '../../core/campaign/campaign-context.service';
import { roleLabels } from '../../core/i18n/labels';
import { NavBadges } from '../../core/navigation/nav-badges';
import { Navigation } from '../../core/navigation/navigation';
import { SessionStore } from '../../core/session/session.store';

/** The logo, the current campaign, the active role's screens and the user card. */
@Component({
  selector: 'app-sidebar',
  imports: [NgIcon, RouterLink, RouterLinkActive],
  providers: [
    provideIcons({
      lucideBuilding2,
      lucideCalendar,
      lucideFileText,
      lucideGauge,
      lucideGraduationCap,
      lucideHouse,
      lucideInbox,
      lucideListOrdered,
      lucideLock,
      lucideLogs,
      lucideSend,
      lucideShieldCheck,
      lucideSparkles,
      lucideUserRound,
      lucideUsers,
    }),
  ],
  host: {
    class:
      'bg-sidebar text-sidebar-foreground flex w-62 shrink-0 flex-col gap-3.5 overflow-y-auto border-r px-3 py-3.5',
  },
  templateUrl: './sidebar.html',
})
export class Sidebar {
  private readonly router = inject(Router);
  private readonly session = inject(SessionStore);
  private readonly navigation = inject(Navigation);

  protected readonly me = inject(AuthService).me;
  protected readonly campaign = inject(CampaignContextService).current;
  protected readonly badges = inject(NavBadges).all;
  protected readonly section = this.navigation.section;

  protected readonly roles = computed(() =>
    this.session.availableRoles().map((role) => ({
      role,
      label: roleLabels[role].label,
      active: role === this.session.activeRole(),
    })),
  );

  protected readonly userDetails = computed(() => {
    const me = this.me();
    return me ? describe(me, this.session.activeRole()) : '';
  });

  protected switchRole(role: RoleType): void {
    this.session.setActiveRole(role);
    void this.router.navigateByUrl(this.navigation.homeUrl());
  }
}

/** For example "Студент · КН-41". */
function describe(me: MeResponse, role: RoleType | null): string {
  switch (role) {
    case 'STUDENT':
      return join('Студент', me.student?.group.code);
    case 'SUPERVISOR': {
      const department = me.supervisor?.departments[0]?.shortName;
      return join(me.supervisor?.position || 'Керівник', department && `каф. ${department}`);
    }
    case 'ADMIN':
      return join('Адміністратор', me.admin?.scope?.name);
    case null:
      return me.email;
  }
}

const join = (...parts: (string | undefined)[]) => parts.filter(Boolean).join(' · ');
