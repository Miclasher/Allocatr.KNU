import { StageDto } from '../../core/api/models';
import { stageTypeLabels } from '../../core/i18n/labels';

const DAY = 24 * 60 * 60 * 1000;
// Deadlines are the university's, wherever the user is.
const timeZone = 'Europe/Kyiv';

const shortDate = new Intl.DateTimeFormat('uk', { day: 'numeric', month: 'short', timeZone });
const longDate = new Intl.DateTimeFormat('uk', { day: 'numeric', month: 'long', timeZone });
const time = new Intl.DateTimeFormat('uk', { hour: '2-digit', minute: '2-digit', timeZone });
const plural = new Intl.PluralRules('uk');

export const byOrder = (stages: readonly StageDto[]): StageDto[] =>
  [...stages].sort((a, b) => a.orderIndex - b.orderIndex);

/** For example "1 жовт – 7 жовт", or one date for a one-day stage. */
export function stageDates({ startsAt, endsAt }: StageDto): string {
  const [start, end] = [startsAt, endsAt].map((date) =>
    shortDate.format(new Date(date)).replace('.', ''),
  );
  return start === end ? start : `${start} – ${end}`;
}

/** The "Зараз: …" label and the note on the nearest deadline. */
export function stageSummary(
  stages: readonly StageDto[],
  now: number,
): { label: string; note: string } {
  const ordered = byOrder(stages);
  const open = ordered.filter((s) => s.status === 'OPEN');

  if (open.length === 0) {
    const next = ordered.find((s) => s.status === 'PLANNED');
    return {
      label: 'немає відкритих етапів',
      note: next
        ? `Наступний етап: ${labels([next])} — з ${longDate.format(new Date(next.startsAt))}`
        : '',
    };
  }

  const end = Math.min(...open.map((s) => Date.parse(s.endsAt)));
  const closing = open.filter((s) => Date.parse(s.endsAt) === end);
  // Say which stages the deadline is for, unless it's all of them.
  const subject = closing.length < open.length ? `${labels(closing)} — до` : 'До';

  return {
    label: labels(open),
    note: `${subject} ${longDate.format(end)}, ${time.format(end)} · ${timeLeft(end - now)}`,
  };
}

const labels = (stages: StageDto[]) => stages.map((s) => stageTypeLabels[s.type].label).join(' + ');

function timeLeft(ms: number): string {
  if (ms <= 0) {
    return 'термін минув';
  }
  const days = Math.floor(ms / DAY);
  if (days === 0) {
    return 'залишилось менше доби';
  }
  switch (plural.select(days)) {
    case 'one':
      return `залишився ${days} день`;
    case 'few':
      return `залишилось ${days} дні`;
    default:
      return `залишилось ${days} днів`;
  }
}
