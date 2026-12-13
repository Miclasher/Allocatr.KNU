import { OVERLAY_DEFAULT_CONFIG } from '@angular/cdk/overlay';
import { TestBed } from '@angular/core/testing';
import { hlm } from './hlm';
import { provideSpartanHlm } from './provide-spartan-hlm';

describe('hlm', () => {
  it('lets the last conflicting Tailwind class win and skips falsy values', () => {
    expect(hlm('px-2 text-sm', null, false, 'px-4')).toBe('text-sm px-4');
  });

  it('keeps a design color next to a font size', () => {
    expect(hlm('text-sm', 'text-primary-text')).toBe('text-sm text-primary-text');
  });
});

describe('provideSpartanHlm', () => {
  it('turns off popover-based overlays so toasts stay on top', () => {
    TestBed.configureTestingModule({ providers: [provideSpartanHlm()] });
    expect(TestBed.inject(OVERLAY_DEFAULT_CONFIG)).toEqual({ usePopover: false });
  });
});
