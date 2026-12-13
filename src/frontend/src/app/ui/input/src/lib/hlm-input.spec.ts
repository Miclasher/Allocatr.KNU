import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { HlmInput } from './hlm-input';

@Component({
  imports: [HlmInput, ReactiveFormsModule],
  template: `
    <input hlmInput [formControl]="control" />
    <input hlmInput [forceInvalid]="invalid()" />
  `,
})
class Host {
  readonly control = new FormControl('', Validators.required);
  readonly invalid = signal(false);
}

describe('HlmInput', () => {
  const render = async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const [bound, plain] = (fixture.nativeElement as HTMLElement).querySelectorAll('input');
    return { fixture, host: fixture.componentInstance, bound, plain };
  };
  const invalid = (input: HTMLInputElement) =>
    input.getAttribute('data-matches-spartan-invalid') === 'true';

  it('works with a form control', async () => {
    const { host, bound } = await render();
    bound.value = 'name@knu.ua';
    bound.dispatchEvent(new Event('input'));
    expect(host.control.value).toBe('name@knu.ua');
  });

  it('looks invalid only after the user has touched an invalid control', async () => {
    const { fixture, bound } = await render();
    expect(invalid(bound)).toBe(false);

    bound.dispatchEvent(new Event('blur'));
    await fixture.whenStable();
    expect(invalid(bound)).toBe(true);
  });

  it('can be forced to look invalid', async () => {
    const { fixture, host, plain } = await render();
    expect(invalid(plain)).toBe(false);
    host.invalid.set(true);
    await fixture.whenStable();
    expect(invalid(plain)).toBe(true);
  });
});
