import { Component, computed, inject, output } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import {
  lucideBell,
  lucideChevronRight,
  lucideMenu,
  lucideMoon,
  lucidePanelLeft,
  lucideSearch,
  lucideSun,
} from '@ng-icons/lucide';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmTooltipImports } from '@spartan-ng/helm/tooltip';
import { filter, map, startWith } from 'rxjs';
import { CampaignContextService } from '../../core/campaign/campaign-context.service';
import { SessionStore } from '../../core/session/session.store';

/** The campaign and page name, and the global actions. */
@Component({
  selector: 'app-header',
  imports: [HlmButtonImports, HlmTooltipImports, NgIcon],
  providers: [
    provideIcons({
      lucideBell,
      lucideChevronRight,
      lucideMenu,
      lucideMoon,
      lucidePanelLeft,
      lucideSearch,
      lucideSun,
    }),
  ],
  templateUrl: './header.html',
})
export class Header {
  private readonly router = inject(Router);
  private readonly session = inject(SessionStore);

  /** The user wants the sidebar on a small screen. */
  readonly openMenu = output();

  protected readonly campaign = inject(CampaignContextService).current;
  protected readonly sidebarCollapsed = this.session.sidebarCollapsed;
  protected readonly dark = computed(() => this.session.theme() === 'dark');

  protected readonly pageTitle = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      startWith(null),
      map(() => this.currentTitle()),
    ),
  );

  protected toggleTheme(): void {
    this.session.setTheme(this.dark() ? 'light' : 'dark');
  }

  protected toggleSidebar(): void {
    this.session.setSidebarCollapsed(!this.sidebarCollapsed());
  }

  private currentTitle(): string | undefined {
    let route = this.router.routerState.snapshot.root;
    while (route.firstChild) {
      route = route.firstChild;
    }
    return route.title;
  }
}
