import { OverlayContainer } from '@angular/cdk/overlay';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideSpartanHlm } from '@spartan-ng/helm/utils';
import { UiKit } from './ui-kit';

describe('UiKit', () => {
  let fixture: ComponentFixture<UiKit>;
  let page: HTMLElement;
  let overlay: HTMLElement;

  const root = document.documentElement;

  const button = (text: string, within: HTMLElement = page) => {
    const match = [...within.querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === text,
    );
    if (!match) throw new Error(`No "${text}" button`);
    return match;
  };

  const click = async (element: HTMLElement) => {
    element.click();
    await fixture.whenStable();
  };

  const create = async () => {
    fixture = TestBed.createComponent(UiKit);
    page = fixture.nativeElement;
    overlay = TestBed.inject(OverlayContainer).getContainerElement();
    await fixture.whenStable();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideSpartanHlm()] });
  });

  afterEach(() => {
    localStorage.clear();
    root.classList.remove('dark');
  });

  it('toggles the dark theme on the document', async () => {
    await create();
    const toggle = page.querySelector<HTMLElement>('#dark-theme')!;
    expect(root.classList.contains('dark')).toBe(false);

    await click(toggle);
    expect(root.classList.contains('dark')).toBe(true);

    await click(toggle);
    expect(root.classList.contains('dark')).toBe(false);
  });

  it('starts with the stored theme', async () => {
    localStorage.setItem('theme', 'dark');
    await create();

    expect(root.classList.contains('dark')).toBe(true);
    expect(page.querySelector('#dark-theme')?.getAttribute('aria-checked')).toBe('true');
  });

  it.each([
    'button',
    'input',
    'label',
    'badge',
    'card',
    'switch',
    'table',
    'tabs',
    'dialog-trigger',
    'dropdown-menu-trigger',
  ])('shows the %s component', async (slot) => {
    await create();
    expect(page.querySelector(`[data-slot="${slot}"]`)).not.toBeNull();
  });

  it('opens and closes the dialog', async () => {
    await create();
    await click(button('Діалог'));
    expect(overlay.querySelector('[role="dialog"]')?.textContent).toContain('Прийняти інвайт?');

    await click(button('Скасувати', overlay));
    await vi.waitFor(() => expect(overlay.querySelector('[role="dialog"]')).toBeNull());
  });

  it('opens the dropdown menu', async () => {
    await create();
    await click(button('Меню'));
    expect(overlay.querySelectorAll('[role="menuitem"]')).toHaveLength(2);
  });

  it('shows a tooltip on hover', async () => {
    await create();
    button('Підказка').dispatchEvent(new PointerEvent('pointerenter', { pointerType: 'mouse' }));
    await vi.waitFor(() => expect(document.body.textContent).toContain('Вільно 3 місця з 5'));
  });

  it('shows a toast', async () => {
    await create();
    await click(button('Сповіщення'));
    await vi.waitFor(() => expect(page.textContent).toContain('Список подано'));
  });

  it('switches tabs and filters commands', async () => {
    await create();
    await click(button('Команди'));
    expect(button('Команди').getAttribute('aria-selected')).toBe('true');

    const search = page.querySelector<HTMLInputElement>('[data-slot="command-input"]')!;
    const visible = () =>
      [...page.querySelectorAll('[data-slot="command-item"]:not([data-hidden])')].map((item) =>
        item.textContent?.trim(),
      );
    expect(visible()).toHaveLength(3);

    search.value = 'пріор';
    search.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(visible()).toEqual(['Пріоритети']);

    search.value = 'немає такого';
    search.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(visible()).toEqual([]);
    expect(page.textContent).toContain('Нічого не знайдено');
  });
});
