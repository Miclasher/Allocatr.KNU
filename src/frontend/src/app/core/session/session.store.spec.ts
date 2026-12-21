import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MeResponse, RoleType } from '../api/models';
import { AuthService } from '../auth/auth.service';
import { fakeMe } from '../testing/me';
import { SessionStore } from './session.store';

describe('SessionStore', () => {
  const root = document.documentElement;
  const me = signal<MeResponse | null | undefined>(undefined);

  const create = () => {
    TestBed.configureTestingModule({ providers: [{ provide: AuthService, useValue: { me } }] });
    const store = TestBed.inject(SessionStore);
    TestBed.tick();
    return store;
  };

  const withRoles = (...roles: [RoleType, boolean][]) =>
    fakeMe({ roles: roles.map(([role, isActive]) => ({ role, isActive, profileId: role })) });

  beforeEach(() => me.set(undefined));

  afterEach(() => {
    localStorage.clear();
    root.classList.remove('dark');
  });

  describe('theme', () => {
    it.each([null, 'light', 'purple'])('is light when %s is stored', (stored) => {
      if (stored) localStorage.setItem('theme', stored);
      expect(create().theme()).toBe('light');
      expect(root.classList.contains('dark')).toBe(false);
    });

    it('restores the dark theme', () => {
      localStorage.setItem('theme', 'dark');
      expect(create().theme()).toBe('dark');
      expect(root.classList.contains('dark')).toBe(true);
    });

    it('applies and stores a change', () => {
      const store = create();

      store.setTheme('dark');
      TestBed.tick();
      expect(root.classList.contains('dark')).toBe(true);
      expect(localStorage.getItem('theme')).toBe('dark');

      store.setTheme('light');
      TestBed.tick();
      expect(root.classList.contains('dark')).toBe(false);
      expect(localStorage.getItem('theme')).toBe('light');
    });
  });

  describe('activeRole', () => {
    it.each([undefined, null, fakeMe({ roles: [] })])('is null without roles', (user) => {
      me.set(user);
      localStorage.setItem('activeRole', 'ADMIN');
      expect(create().activeRole()).toBeNull();
    });

    it('is the first role by default', () => {
      me.set(withRoles(['SUPERVISOR', true], ['ADMIN', true]));
      expect(create().activeRole()).toBe('SUPERVISOR');
    });

    it('restores the stored role', () => {
      localStorage.setItem('activeRole', 'ADMIN');
      me.set(withRoles(['SUPERVISOR', true], ['ADMIN', true]));
      expect(create().activeRole()).toBe('ADMIN');
    });

    it.each(['ADMIN', 'nonsense'])('ignores a stored role the user lacks: %s', (stored) => {
      localStorage.setItem('activeRole', stored);
      me.set(withRoles(['STUDENT', true]));
      expect(create().activeRole()).toBe('STUDENT');
    });

    it('skips inactive roles', () => {
      localStorage.setItem('activeRole', 'STUDENT');
      me.set(withRoles(['STUDENT', false], ['SUPERVISOR', true]));
      const store = create();
      expect(store.availableRoles()).toEqual(['SUPERVISOR']);
      expect(store.activeRole()).toBe('SUPERVISOR');
    });

    it('switches and stores the role, and follows changes to the user', () => {
      me.set(withRoles(['SUPERVISOR', true], ['ADMIN', true]));
      const store = create();

      store.setActiveRole('ADMIN');
      expect(store.activeRole()).toBe('ADMIN');
      expect(localStorage.getItem('activeRole')).toBe('ADMIN');

      me.set(withRoles(['SUPERVISOR', true]));
      expect(store.activeRole()).toBe('SUPERVISOR');
    });
  });

  describe('sidebarCollapsed', () => {
    it.each([null, 'false', 'nonsense'])('is off when %s is stored', (stored) => {
      if (stored) localStorage.setItem('sidebarCollapsed', stored);
      expect(create().sidebarCollapsed()).toBe(false);
    });

    it('restores the collapsed sidebar', () => {
      localStorage.setItem('sidebarCollapsed', 'true');
      expect(create().sidebarCollapsed()).toBe(true);
    });

    it('stores a change', () => {
      const store = create();
      store.setSidebarCollapsed(true);
      expect(store.sidebarCollapsed()).toBe(true);
      expect(localStorage.getItem('sidebarCollapsed')).toBe('true');

      store.setSidebarCollapsed(false);
      expect(store.sidebarCollapsed()).toBe(false);
      expect(localStorage.getItem('sidebarCollapsed')).toBe('false');
    });
  });

  describe('campaignId', () => {
    it('is null by default', () => {
      expect(create().campaignId()).toBeNull();
    });

    it('restores the stored id', () => {
      localStorage.setItem('campaignId', 'c1');
      expect(create().campaignId()).toBe('c1');
    });

    it('stores a change', () => {
      const store = create();
      store.setCampaignId('c2');
      expect(store.campaignId()).toBe('c2');
      expect(localStorage.getItem('campaignId')).toBe('c2');
    });
  });
});
