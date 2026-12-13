import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HlmLabel } from './hlm-label';

@Component({
  imports: [HlmLabel],
  template: `<label hlmLabel for="email">Пошта</label><input id="email" />`,
})
class Host {}

describe('HlmLabel', () => {
  it('labels its control', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('label')!.htmlFor).toBe('email');
    expect(element.querySelector('label')!.classList).toContain('font-medium');
  });
});
