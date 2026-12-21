import { fakeStage } from '../../core/testing/campaign';
import { byOrder, stageDates, stageSummary } from './stage-summary';

describe('stageDates', () => {
  it('shows the range in Kyiv time', () => {
    // 22:00 UTC on 31 October is already 1 November in Kyiv.
    expect(stageDates(fakeStage())).toBe('1 лист – 25 лист');
  });

  it('shows a one-day stage as one date', () => {
    const stage = fakeStage({ startsAt: '2026-11-24T22:00:00Z', endsAt: '2026-11-25T21:59:00Z' });
    expect(stageDates(stage)).toBe('25 лист');
  });
});

describe('byOrder', () => {
  it('sorts a copy by orderIndex', () => {
    const stages = [fakeStage({ id: 'b', orderIndex: 1 }), fakeStage({ id: 'a', orderIndex: 0 })];
    expect(byOrder(stages).map((s) => s.id)).toEqual(['a', 'b']);
    expect(stages.map((s) => s.id)).toEqual(['b', 'a']);
  });
});

describe('stageSummary', () => {
  const now = Date.parse('2026-11-20T10:00:00Z');
  const invites = fakeStage({ id: 'i', type: 'DIRECT_INVITES', orderIndex: 1 });
  const priorities = fakeStage({ id: 'p', orderIndex: 2 });

  it('joins the open stages in order', () => {
    const quotas = fakeStage({ type: 'QUOTA_SETUP', orderIndex: 0, status: 'CLOSED' });
    expect(stageSummary([priorities, quotas, invites], now)).toEqual({
      label: 'Прямі інвайти + Пріоритети',
      note: 'До 25 листопада, 23:59 · залишилось 5 днів',
    });
  });

  it('says which open stage closes first', () => {
    const early = { ...invites, endsAt: '2026-11-22T21:59:00Z' };
    expect(stageSummary([early, priorities], now).note).toBe(
      'Прямі інвайти — до 22 листопада, 23:59 · залишилось 2 дні',
    );
  });

  it.each([
    ['2026-11-04T21:59:00Z', 'залишився 21 день'],
    ['2026-11-14T21:59:00Z', 'залишилось 11 днів'],
    ['2026-11-22T21:59:00Z', 'залишилось 3 дні'],
    ['2026-11-24T21:59:00Z', 'залишився 1 день'],
    ['2026-11-24T21:59:01Z', 'залишилось менше доби'],
    ['2026-11-25T21:58:59Z', 'залишилось менше доби'],
    ['2026-11-25T21:59:00Z', 'термін минув'],
    ['2026-11-27T00:00:00Z', 'термін минув'],
  ])('at %s says "%s"', (time, expected) => {
    expect(stageSummary([priorities], Date.parse(time)).note).toBe(
      `До 25 листопада, 23:59 · ${expected}`,
    );
  });

  it('announces the next stage when none is open', () => {
    const closed = { ...invites, status: 'CLOSED' as const };
    const planned = { ...priorities, status: 'PLANNED' as const };
    expect(stageSummary([closed, planned], now)).toEqual({
      label: 'немає відкритих етапів',
      note: 'Наступний етап: Пріоритети — з 1 листопада',
    });
  });

  it.each([[[]], [[{ ...invites, status: 'CLOSED' as const }]]])(
    'has no note when nothing is left',
    (stages) => {
      expect(stageSummary(stages, now)).toEqual({ label: 'немає відкритих етапів', note: '' });
    },
  );
});
