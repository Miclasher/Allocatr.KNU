import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MeResponse } from '../api/models';
import { AuthService } from '../auth/auth.service';
import { fakeMe } from '../testing/me';
import { NavBadge, NavBadges } from './nav-badges';

describe('NavBadges', () => {
  const me = signal<MeResponse | null>(null);
  const quota: NavBadge = { kind: 'quota', text: '3/5' };
  const count: NavBadge = { kind: 'count', text: '1' };
  let badges: NavBadges;

  beforeEach(() => {
    me.set(fakeMe());
    TestBed.configureTestingModule({ providers: [{ provide: AuthService, useValue: { me } }] });
    badges = TestBed.inject(NavBadges);
  });

  it('sets, replaces and removes a badge without touching the others', () => {
    expect(badges.all()).toEqual({});

    badges.set('/s/preferences', quota);
    badges.set('/s/assignment', count);
    expect(badges.all()).toEqual({ '/s/preferences': quota, '/s/assignment': count });

    badges.set('/s/preferences', { kind: 'quota', text: '4/5' });
    badges.set('/s/assignment', null);
    expect(badges.all()).toEqual({ '/s/preferences': { kind: 'quota', text: '4/5' } });
  });

  it('ignores removing a badge that is not there', () => {
    badges.set('/s/topic', null);
    expect(badges.all()).toEqual({});
  });

  it('forgets the badges when the user changes, but not when the same user is refetched', () => {
    badges.set('/s/preferences', quota);
    me.set(fakeMe({ firstName: 'Олег' }));
    expect(badges.all()).toEqual({ '/s/preferences': quota });

    me.set(fakeMe({ id: 'user-2' }));
    expect(badges.all()).toEqual({});
  });
});
