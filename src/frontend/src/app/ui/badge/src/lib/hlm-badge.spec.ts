import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HlmBadge, type BadgeVariants } from './hlm-badge';

@Component({ imports: [HlmBadge], template: `<span hlmBadge [variant]="variant()">Статус</span>` })
class Host {
  readonly variant = signal<BadgeVariants['variant']>('default');
}

describe('HlmBadge', () => {
  it.each([
    ['default', 'bg-primary', 'text-primary-foreground'],
    ['soft', 'bg-primary-soft', 'text-primary-soft-fg'],
    ['success', 'bg-success-soft', 'text-success'],
    ['warning', 'bg-warning-soft', 'text-warning'],
    ['secondary', 'bg-secondary', 'text-secondary-foreground'],
    ['outline', 'border-border', 'text-foreground'],
    ['destructive', 'text-destructive'],
    ['ghost', 'hover:bg-muted'],
    ['link', 'text-primary-text'],
  ] as const)('styles the %s variant with the design tokens', async (variant, ...expected) => {
    const fixture = TestBed.createComponent(Host);
    fixture.componentInstance.variant.set(variant);
    await fixture.whenStable();

    const badge = (fixture.nativeElement as HTMLElement).querySelector('span')!;
    expect([...badge.classList]).toEqual(expect.arrayContaining(expected));
    expect(badge.dataset['variant']).toBe(variant);
  });
});
