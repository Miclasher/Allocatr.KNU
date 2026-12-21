import * as labels from './labels';

// The `Labels<E>` type already makes the compiler reject a missing or unknown enum value.
describe('labels', () => {
  const maps = Object.entries(labels) as [string, Record<string, labels.EnumLabel>][];

  it('covers every enum of the API', () => {
    expect(maps).toHaveLength(22);
  });

  it.each(maps)('%s has a distinct label for each value', (_, map) => {
    const texts = Object.values(map).map((entry) => entry.label);
    expect(texts.every((text) => text.trim() !== '')).toBe(true);
    expect(new Set(texts).size).toBe(texts.length);
  });

  it.each(maps.filter(([name]) => name !== 'fileFormatLabels'))('%s is in Ukrainian', (_, map) => {
    for (const { label } of Object.values(map)) {
      expect(label).toMatch(/^[А-ЯҐЄІЇа-яґєії’ ]+$/);
    }
  });

  it('matches the design', () => {
    expect(labels.stageTypeLabels.DIRECT_INVITES.label).toBe('Прямі інвайти');
    expect(labels.stageStatusLabels.OPEN).toEqual({ label: 'Відкрито', variant: 'soft' });
    expect(labels.invitationStatusLabels.PENDING).toEqual({ label: 'Очікує', variant: 'warning' });
    expect(labels.preferenceListStatusLabels.SUBMITTED).toEqual({
      label: 'Подано',
      variant: 'success',
    });
    expect(labels.topicStatusLabels.REVISION_REQUESTED).toEqual({
      label: 'Потрібні правки',
      variant: 'soft',
    });
    expect(labels.auditOutcomeLabels.DENIED).toEqual({ label: 'Відмовлено', variant: 'warning' });
  });
});
