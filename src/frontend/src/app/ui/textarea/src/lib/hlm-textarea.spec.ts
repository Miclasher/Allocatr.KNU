import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { HlmTextarea } from './hlm-textarea';

@Component({
  imports: [HlmTextarea, ReactiveFormsModule],
  template: `<textarea hlmTextarea [formControl]="control"></textarea>`,
})
class Host {
  readonly control = new FormControl('', Validators.required);
}

describe('HlmTextarea', () => {
  it('works with a form control and looks invalid once touched', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const textarea = (fixture.nativeElement as HTMLElement).querySelector('textarea')!;

    textarea.dispatchEvent(new Event('blur'));
    await fixture.whenStable();
    expect(textarea.getAttribute('data-matches-spartan-invalid')).toBe('true');

    textarea.value = 'Мотивація';
    textarea.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(fixture.componentInstance.control.value).toBe('Мотивація');
    expect(textarea.getAttribute('data-matches-spartan-invalid')).not.toBe('true');
  });
});
