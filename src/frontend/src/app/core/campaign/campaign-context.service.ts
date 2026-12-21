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

  // What the loaded campaign belongs to. Another user or selection resets it; refetching the same
  // user doesn't.
  private readonly key = computed(() => `${this.auth.me()?.id}/${this.session.campaignId()}`);

  private readonly state = linkedSignal<string, CampaignContext | null | undefined>({
    source: this.key,
    computation: () => undefined,
  });

  /** Null when the user has no current campaign, undefined until it's loaded. */
  readonly current = this.state.asReadonly();

  load(): Observable<CampaignContext | null> {
    const key = this.key();
    const campaignId = this.session.campaignId();

    return this.api.get<CampaignContext | null>('/campaigns/current', { campaignId }).pipe(
      tap((campaign) => {
        // Ignore a response that arrives after the user or the selection has changed.
        if (key === this.key()) {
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
