import { Injectable, computed, inject, linkedSignal } from '@angular/core';
import { AuthService } from '../auth/auth.service';

export interface NavBadge {
  /** `count` needs attention, `quota` is a quiet "3/5", `locked` is a padlock. */
  kind: 'count' | 'quota' | 'locked';
  /** The visible text; for `locked`, what screen readers say. */
  text: string;
}

/** Badges next to the sidebar items, by path. The screens' own services set them. */
@Injectable({ providedIn: 'root' })
export class NavBadges {
  private readonly auth = inject(AuthService);

  // Another user starts without badges. Refetching the same user keeps them.
  private readonly userId = computed(() => this.auth.me()?.id);
  private readonly state = linkedSignal<string | undefined, Readonly<Record<string, NavBadge>>>({
    source: this.userId,
    computation: () => ({}),
  });

  readonly all = this.state.asReadonly();

  /** Shows a badge, or removes it when it's null. */
  set(path: string, badge: NavBadge | null): void {
    this.state.update((badges) => {
      const next = { ...badges };
      if (badge) {
        next[path] = badge;
      } else {
        delete next[path];
      }
      return next;
    });
  }
}
