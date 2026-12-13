import { OverlayContainer } from '@angular/cdk/overlay';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HlmTooltip } from './hlm-tooltip';

@Component({
  imports: [HlmTooltip],
  template: `
    <button hlmTooltip="Підказка" [tooltipDisabled]="disabled()" [showDelay]="0" [hideDelay]="0">
      Дія
    </button>
  `,
})
class Host {
  readonly disabled = signal(false);
}

describe('HlmTooltip', () => {
  const render = async (disabled = false) => {
    const fixture = TestBed.createComponent(Host);
    fixture.componentInstance.disabled.set(disabled);
    await fixture.whenStable();
    const button = (fixture.nativeElement as HTMLElement).querySelector('button')!;
    const overlay = TestBed.inject(OverlayContainer).getContainerElement();
    const pointer = (type: string) =>
      button.dispatchEvent(new PointerEvent(type, { pointerType: 'mouse' }));
    return { overlay, pointer };
  };

  it('shows on hover and hides afterwards', async () => {
    const { overlay, pointer } = await render();
    pointer('pointerenter');
    await vi.waitFor(() => expect(overlay.textContent).toContain('Підказка'));
    pointer('pointerleave');
    await vi.waitFor(() => expect(overlay.textContent).not.toContain('Підказка'));
  });

  it('stays hidden when disabled', async () => {
    const { overlay, pointer } = await render(true);
    pointer('pointerenter');
    await new Promise((resolve) => setTimeout(resolve, 50));
    expect(overlay.textContent).not.toContain('Підказка');
  });
});
