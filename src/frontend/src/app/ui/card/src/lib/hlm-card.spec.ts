import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HlmCardImports, provideHlmCardConfig } from '../index';

@Component({
  imports: [HlmCardImports],
  template: `
    <section hlmCard>
      <div hlmCardHeader>
        <h2 hlmCardTitle>Заголовок</h2>
        <p hlmCardDescription>Опис</p>
        <div hlmCardAction>Дія</div>
      </div>
      <div hlmCardContent>Вміст</div>
      <div hlmCardFooter>Підсумок</div>
    </section>
    <section hlmCard size="sm"></section>
  `,
})
class Host {}

describe('HlmCard', () => {
  const render = async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };
  const sizes = (element: HTMLElement) =>
    [...element.querySelectorAll<HTMLElement>('section')].map((card) => card.dataset['size']);

  it('styles the card with the design border, radius and shadow', async () => {
    const card = (await render()).querySelector('section')!;
    expect([...card.classList]).toEqual(
      expect.arrayContaining(['bg-card', 'border', 'border-border', 'rounded-lg', 'shadow-xs']),
    );
  });

  it.each(['header', 'title', 'description', 'action', 'content', 'footer'])(
    'marks the %s slot',
    async (slot) => {
      expect((await render()).querySelector(`[data-slot="card-${slot}"]`)).not.toBeNull();
    },
  );

  it('uses the default size unless one is set', async () => {
    expect(sizes(await render())).toEqual(['default', 'sm']);
  });

  it('takes the default size from the config', async () => {
    TestBed.configureTestingModule({ providers: [provideHlmCardConfig({ size: 'sm' })] });
    expect(sizes(await render())).toEqual(['sm', 'sm']);
  });
});
