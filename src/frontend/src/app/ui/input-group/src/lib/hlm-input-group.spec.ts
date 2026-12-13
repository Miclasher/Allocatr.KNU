import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HlmInputGroupImports } from '../index';

@Component({
  imports: [HlmInputGroupImports],
  template: `
    <hlm-input-group>
      <input hlmInputGroupInput />
      <hlm-input-group-addon align="inline-end">
        <hlm-input-group-text>@knu.ua</hlm-input-group-text>
        <button hlmInputGroupButton>Очистити</button>
        <button hlmInputGroupButton type="submit" size="sm">Надіслати</button>
      </hlm-input-group-addon>
    </hlm-input-group>
    <hlm-input-group><textarea hlmInputGroupTextarea></textarea></hlm-input-group>
  `,
})
class Host {}

describe('HlmInputGroup', () => {
  const render = async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };

  it('groups the controls without their own border', async () => {
    const element = await render();
    expect(element.querySelectorAll('hlm-input-group[role="group"]')).toHaveLength(2);
    for (const control of element.querySelectorAll('input, textarea')) {
      expect(control.getAttribute('data-slot')).toBe('input-group-control');
      expect(control.classList).toContain('border-0');
    }
  });

  it('places the addon where asked', async () => {
    const addon = (await render()).querySelector('hlm-input-group-addon')!;
    expect(addon.getAttribute('data-align')).toBe('inline-end');
    expect(addon.textContent).toContain('@knu.ua');
  });

  it('does not submit a form unless the button asks to', async () => {
    const [clear, send] = (await render()).querySelectorAll('button');
    expect([clear.type, clear.dataset['size']]).toEqual(['button', 'xs']);
    expect([send.type, send.dataset['size']]).toEqual(['submit', 'sm']);
  });
});
