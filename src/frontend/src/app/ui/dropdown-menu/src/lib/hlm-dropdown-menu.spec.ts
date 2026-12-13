import { OverlayContainer } from '@angular/cdk/overlay';
import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HlmDropdownMenuImports } from '../index';

@Component({
  imports: [HlmDropdownMenuImports],
  template: `
    <button [hlmDropdownMenuTrigger]="menu">Меню</button>
    <ng-template #menu>
      <hlm-dropdown-menu>
        <hlm-dropdown-menu-group>
          <button hlmDropdownMenuItem id="edit" (triggered)="log.push('edit')">
            Редагувати <hlm-dropdown-menu-shortcut>⌘E</hlm-dropdown-menu-shortcut>
          </button>
          <button hlmDropdownMenuItem id="delete" disabled (triggered)="log.push('delete')">
            Видалити
          </button>
        </hlm-dropdown-menu-group>
        <button
          hlmDropdownMenuCheckbox
          id="free"
          [checked]="free()"
          (triggered)="free.set(!free())"
        >
          <hlm-dropdown-menu-checkbox-indicator /> Вільні
        </button>
        <hlm-dropdown-menu-group>
          <button
            hlmDropdownMenuRadio
            id="gpa"
            [checked]="sort() === 'gpa'"
            (triggered)="sort.set('gpa')"
          >
            <hlm-dropdown-menu-radio-indicator /> Бал
          </button>
          <button
            hlmDropdownMenuRadio
            id="score"
            [checked]="sort() === 'score'"
            (triggered)="sort.set('score')"
          >
            <hlm-dropdown-menu-radio-indicator /> Збіг
          </button>
        </hlm-dropdown-menu-group>
        <button hlmDropdownMenuItem id="more" [hlmDropdownMenuSubTrigger]="sub">
          Ще <hlm-dropdown-menu-item-sub-indicator />
        </button>
      </hlm-dropdown-menu>
    </ng-template>
    <ng-template #sub>
      <hlm-dropdown-menu-sub>
        <button hlmDropdownMenuItem id="export">Експорт</button>
      </hlm-dropdown-menu-sub>
    </ng-template>
  `,
})
class Host {
  readonly log: string[] = [];
  readonly free = signal(false);
  readonly sort = signal<'gpa' | 'score'>('gpa');
}

describe('HlmDropdownMenu', () => {
  let fixture: ComponentFixture<Host>;
  let host: Host;
  let overlay: HTMLElement;

  const item = (id: string) => overlay.querySelector<HTMLElement>(`#${id}`);
  const click = async (element: HTMLElement) => {
    element.click();
    await fixture.whenStable();
  };
  const checked = (id: string) => item(id)!.getAttribute('aria-checked');

  beforeEach(async () => {
    fixture = TestBed.createComponent(Host);
    host = fixture.componentInstance;
    overlay = TestBed.inject(OverlayContainer).getContainerElement();
    await fixture.whenStable();
    await click((fixture.nativeElement as HTMLElement).querySelector('button')!);
  });

  it('runs an item and closes', async () => {
    await click(item('edit')!);
    expect(host.log).toEqual(['edit']);
    expect(item('edit')).toBeNull();
  });

  it('ignores a disabled item', async () => {
    await click(item('delete')!);
    expect(host.log).toEqual([]);
    expect(item('delete')).not.toBeNull();
  });

  it('toggles a checkbox item and stays open', async () => {
    expect(checked('free')).toBe('false');
    await click(item('free')!);
    expect(checked('free')).toBe('true');
  });

  it('moves the radio selection and stays open', async () => {
    await click(item('score')!);
    expect([checked('gpa'), checked('score')]).toEqual(['false', 'true']);
  });

  it('opens a submenu', async () => {
    expect(item('export')).toBeNull();
    await click(item('more')!);
    expect(item('export')).not.toBeNull();
  });
});
