import { A11yModule } from '@angular/cdk/a11y';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, NavigationSkipped, Router, RouterOutlet } from '@angular/router';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { ApiError } from '../../core/api/api-error';
import { CampaignContextService } from '../../core/campaign/campaign-context.service';
import { Navigation } from '../../core/navigation/navigation';
import { SessionStore } from '../../core/session/session.store';
import { Header } from '../header/header';
import { Sidebar } from '../sidebar/sidebar';
import { StageStrip } from '../stage-strip/stage-strip';

/** The frame around every screen of an onboarded user. */
@Component({
  selector: 'app-shell',
  imports: [A11yModule, Header, HlmButtonImports, RouterOutlet, Sidebar, StageStrip],
  host: { '(document:keydown.escape)': 'closeMenu()' },
  templateUrl: './shell.html',
})
export class Shell {
  private readonly campaigns = inject(CampaignContextService);

  protected readonly campaign = this.campaigns.current;
  protected readonly campaignFailed = signal(false);
  protected readonly sidebarCollapsed = inject(SessionStore).sidebarCollapsed;
  /** The sidebar drawer of small screens. */
  protected readonly menuOpen = signal(false);

  private readonly campaignLoads = takeUntilDestroyed();

  constructor() {
    const navigation = inject(Navigation);

    inject(Router)
      .events.pipe(takeUntilDestroyed())
      .subscribe((event) => {
        if (event instanceof NavigationEnd) {
          navigation.followUrl(event.urlAfterRedirects);
        }
        // Skipped: the user picked the page that is already open.
        if (event instanceof NavigationEnd || event instanceof NavigationSkipped) {
          this.closeMenu();
        }
      });

    this.loadCampaign();
  }

  protected loadCampaign(): void {
    this.campaignFailed.set(false);
    this.campaigns
      .load()
      .pipe(this.campaignLoads)
      .subscribe({
        // 404: there is no such campaign, so there is nothing to retry.
        error: (error: unknown) =>
          this.campaignFailed.set(!(error instanceof ApiError && error.status === 404)),
      });
  }

  protected closeMenu(): void {
    this.menuOpen.set(false);
  }
}
