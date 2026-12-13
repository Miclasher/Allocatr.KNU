import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { toast } from '@spartan-ng/brain/sonner';
import { HlmToaster } from './hlm-toaster';

@Component({
  imports: [HlmToaster],
  template: `<hlm-toaster
    [theme]="theme()"
    [toastOptions]="{ classes: { toast: 'custom-toast' } }"
  />`,
})
class Host {
  readonly theme = signal<'light' | 'dark'>('light');
}

describe('HlmToaster', () => {
  let fixture: ComponentFixture<Host>;
  let element: HTMLElement;

  const shown = async () => {
    await vi.waitFor(() => expect(element.querySelector('[data-sonner-toast]')).not.toBeNull());
    return element.querySelector<HTMLElement>('[data-sonner-toast]')!;
  };
  const button = (text: string) =>
    [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;

  beforeEach(async () => {
    fixture = TestBed.createComponent(Host);
    element = fixture.nativeElement;
    await fixture.whenStable();
  });

  afterEach(() => toast.dismiss());

  it.each(['success', 'error', 'info', 'warning'] as const)(
    'shows a %s toast with an icon',
    async (type) => {
      toast[type]('Повідомлення');
      const item = await shown();
      expect(item.textContent).toContain('Повідомлення');
      expect(item.dataset['type']).toBe(type);
      expect(item.querySelector('ng-icon')).not.toBeNull();
    },
  );

  it('adds custom classes to the design ones', async () => {
    toast('Повідомлення');
    const { classList } = await shown();
    expect([...classList]).toEqual(
      expect.arrayContaining(['rounded-lg!', 'font-sans!', 'custom-toast']),
    );
  });

  it('runs the action and cancel callbacks', async () => {
    const onAction = vi.fn();
    const onCancel = vi.fn();
    toast('Повідомлення', {
      action: { label: 'Повернути', onClick: onAction },
      cancel: { label: 'Сховати', onClick: onCancel },
    });
    await shown();

    button('Повернути').click();
    expect(onAction).toHaveBeenCalledOnce();
    button('Сховати').click();
    expect(onCancel).toHaveBeenCalledOnce();
  });

  it('follows the theme', async () => {
    fixture.componentInstance.theme.set('dark');
    toast('Повідомлення');
    await shown();
    await fixture.whenStable();
    expect(element.querySelector('[data-sonner-toaster]')?.getAttribute('data-theme')).toBe('dark');
  });
});
