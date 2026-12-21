import { TestBed } from '@angular/core/testing';
import { StageDto } from '../../core/api/models';
import { fakeStage } from '../../core/testing/campaign';
import { StageStrip } from './stage-strip';

describe('StageStrip', () => {
  const create = async (stages: StageDto[]) => {
    const fixture = TestBed.createComponent(StageStrip);
    fixture.componentRef.setInput('stages', stages);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };
  const text = (element: Element) => element.textContent?.replace(/\s+/g, ' ').trim();

  it('shows the open stage and every stage in order with its status and dates', async () => {
    const strip = await create([
      fakeStage({ id: 'c', type: 'DOCUMENTS', orderIndex: 2, status: 'PLANNED' }),
      fakeStage({ id: 'b', orderIndex: 1 }),
      fakeStage({ id: 'a', type: 'QUOTA_SETUP', orderIndex: 0, status: 'CLOSED' }),
    ]);

    expect(text(strip.querySelector('[data-slot="badge"]')!)).toBe('Зараз: Пріоритети');
    expect(strip.textContent).toContain('До 25 листопада, 23:59');
    const items = [...strip.querySelectorAll('li')];
    expect(items.map((li) => li.dataset['status'])).toEqual(['CLOSED', 'OPEN', 'PLANNED']);
    expect(items.map((li) => [...li.querySelectorAll('span')].map(text))).toEqual([
      ['01', 'Квоти', 'Закрито'],
      ['02', 'Пріоритети', 'Відкрито'],
      ['03', 'Заяви', 'Заплановано'],
    ]);
    expect(items[1].textContent).toContain('1 лист – 25 лист');
    expect(strip.querySelectorAll('.open-bar')).toHaveLength(1);
  });

  it('leaves the note out when there is nothing to announce', async () => {
    const strip = await create([fakeStage({ status: 'CLOSED' })]);
    expect(text(strip.querySelector('section > div')!)).toBe('Зараз: немає відкритих етапів');
  });

  it('can be scrolled with the keyboard', async () => {
    const strip = await create([fakeStage()]);
    expect(strip.querySelector('[aria-label="Перелік етапів"]')?.getAttribute('tabindex')).toBe(
      '0',
    );
  });
});
