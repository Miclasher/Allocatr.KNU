import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HlmButton, type ButtonVariants } from './hlm-button';

@Component({
  imports: [HlmButton],
  template: `<button hlmBtn [variant]="variant()" [size]="size()" [disabled]="disabled()">
    Дія
  </button>`,
})
class Host {
  readonly variant = signal<ButtonVariants['variant']>('default');
  readonly size = signal<ButtonVariants['size']>('default');
  readonly disabled = signal(false);
}

describe('HlmButton', () => {
  const render = async (setup: (host: Host) => void) => {
    const fixture = TestBed.createComponent(Host);
    setup(fixture.componentInstance);
    await fixture.whenStable();
    return (fixture.nativeElement as HTMLElement).querySelector('button')!;
  };

  it.each([
    ['default', 'bg-primary', 'text-primary-foreground'],
    ['outline', 'border-border', 'bg-background'],
    ['secondary', 'bg-secondary', 'text-secondary-foreground'],
    ['ghost', 'hover:bg-muted'],
    ['destructive', 'border-primary/40', 'text-primary-text'],
    ['link', 'text-primary-text'],
  ] as const)('styles the %s variant with the design tokens', async (variant, ...expected) => {
    const button = await render((host) => host.variant.set(variant));
    expect([...button.classList]).toEqual(expect.arrayContaining(expected));
  });

  it.each([
    ['default', 'h-9'],
    ['sm', 'h-8'],
    ['lg', 'h-10'],
    ['xs', 'h-6'],
    ['icon', 'size-9'],
    ['icon-xs', 'size-6'],
    ['icon-sm', 'size-8'],
    ['icon-lg', 'size-10'],
  ] as const)('applies the %s size', async (size, height) => {
    const button = await render((host) => host.size.set(size));
    expect(button.classList).toContain(height);
  });

  it('is disabled when asked', async () => {
    expect((await render((host) => host.disabled.set(true))).disabled).toBe(true);
  });
});
