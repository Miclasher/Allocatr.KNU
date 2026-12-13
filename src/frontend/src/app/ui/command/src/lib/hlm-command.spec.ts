import { OverlayContainer } from '@angular/cdk/overlay';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HlmCommandImports } from '../index';

@Component({
  imports: [HlmCommandImports],
  template: `
    <hlm-command-dialog [state]="state()" (stateChange)="state.set($event)">
      <hlm-command>
        <hlm-command-input placeholder="Перейти до…" />
        <hlm-command-list>
          <hlm-command-group>
            <hlm-command-group-label>Екрани</hlm-command-group-label>
            <button hlmCommandItem value="Профіль" (selected)="chosen.push('Профіль')">
              Профіль <hlm-command-shortcut>⌘P</hlm-command-shortcut>
            </button>
            <button hlmCommandItem value="Журнал" (selected)="chosen.push('Журнал')">Журнал</button>
          </hlm-command-group>
          <hlm-command-separator />
        </hlm-command-list>
        <div *hlmCommandEmptyState hlmCommandEmpty>Нічого не знайдено</div>
      </hlm-command>
    </hlm-command-dialog>
  `,
})
class Host {
  readonly state = signal<'open' | 'closed'>('open');
  readonly chosen: string[] = [];
}

describe('HlmCommand', () => {
  const render = async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const overlay = TestBed.inject(OverlayContainer).getContainerElement();
    const search = overlay.querySelector<HTMLInputElement>('[data-slot="command-input"]')!;
    const press = async (key: string, keyCode: number) => {
      search.dispatchEvent(new KeyboardEvent('keydown', { key, keyCode, bubbles: true }));
      await fixture.whenStable();
    };
    const type = async (text: string) => {
      search.value = text;
      search.dispatchEvent(new Event('input'));
      await fixture.whenStable();
    };
    return { fixture, host: fixture.componentInstance, overlay, search, press, type };
  };

  it('opens in a dialog with a Ukrainian accessible name', async () => {
    const { overlay } = await render();
    expect(overlay.querySelector('[role="dialog"] h2')?.textContent).toBe('Палітра команд');
  });

  it('chooses items with the keyboard', async () => {
    const { host, press } = await render();
    await press('Enter', 13);
    await press('ArrowDown', 40);
    await press('Enter', 13);
    expect(host.chosen).toEqual(['Профіль', 'Журнал']);
  });

  it('chooses the filtered item', async () => {
    const { host, press, type } = await render();
    await type('журн');
    await press('Enter', 13);
    expect(host.chosen).toEqual(['Журнал']);
  });

  it('shows the empty state only when nothing matches', async () => {
    const { overlay, type } = await render();
    expect(overlay.textContent).not.toContain('Нічого не знайдено');
    await type('xyz');
    expect(overlay.textContent).toContain('Нічого не знайдено');
  });

  it('closes when the state changes', async () => {
    const { fixture, host, overlay } = await render();
    host.state.set('closed');
    await fixture.whenStable();
    await vi.waitFor(() => expect(overlay.querySelector('[role="dialog"]')).toBeNull());
  });
});
