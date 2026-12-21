import { Injectable, computed, inject, linkedSignal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { ApiClient } from '../api/api-client';
import { CampaignContext } from '../api/models';
import { AuthService } from '../auth/auth.service';
import { SessionStore } from '../session/session.store';

/** The campaign that the header shows and the screens work with. */
@Injectable({ providedIn: 'root' })
export class CampaignContextService {
  private readonly api = inject(ApiClient);
  private readonly auth = inject(AuthService);
  private readonly session = inject(SessionStore);

  // A computed, so refetching the same user doesn't reset the campaign; another user does.
  private readonly userId = computed(() => this.auth.me()?.id);

  private readonly state = linkedSignal<string | undefined, CampaignContext | null | undefined>({
    source: this.userId,
    computation: () => undefined,
  });

  /** Null when the user has no current campaign, undefined until it's loaded. */
  readonly current = this.state.asReadonly();

  load(): Observable<CampaignContext | null> {
    const userId = this.userId();
    const campaignId = this.session.campaignId();

    return this.api.get<CampaignContext | null>('/campaigns/current', { campaignId }).pipe(
      tap((campaign) => {
        // Ignore a response that arrives after the user or the selection has changed.
        if (userId === this.userId() && campaignId === this.session.campaignId()) {
          this.state.set(campaign);
        }
      }),
    );
  }

  /** Remembers the campaign and loads it. */
  select(campaignId: string): Observable<CampaignContext | null> {
    this.session.setCampaignId(campaignId);
    return this.load();
  }
}
