import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { HlmSwitch } from './hlm-switch';

@Component({
  imports: [HlmSwitch, ReactiveFormsModule],
  template: `
    <hlm-switch inputId="form" aria-label="У формі" [formControl]="control" />
    <hlm-switch
      inputId="plain"
      size="sm"
      [checked]="checked()"
      [disabled]="disabled()"
      (checkedChange)="changes.push($event)"
    />
  `,
})
class Host {
  readonly control = new FormControl(true);
  readonly checked = signal(false);
  readonly disabled = signal(false);
  readonly changes: boolean[] = [];
}

describe('HlmSwitch', () => {
  let fixture: ComponentFixture<Host>;
  let host: Host;

  const toggle = (id: string) =>
    (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(`button#${id}`)!;
  const isOn = (id: string) => toggle(id).getAttribute('aria-checked') === 'true';

  beforeEach(async () => {
    fixture = TestBed.createComponent(Host);
    host = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('shows the form value and follows it', async () => {
    expect(isOn('form')).toBe(true);

    host.control.setValue(false);
    await fixture.whenStable();
    expect(isOn('form')).toBe(false);
  });

  it('treats a null form value as off', async () => {
    host.control.setValue(null);
    await fixture.whenStable();
    expect(isOn('form')).toBe(false);
  });

  it('writes a click back to the form', async () => {
    toggle('form').click();
    await fixture.whenStable();
    expect(host.control.value).toBe(false);
    expect(host.control.dirty).toBe(true);
  });

  it('marks the form control as touched on blur', async () => {
    expect(host.control.touched).toBe(false);
    toggle('form').focus();
    toggle('form').blur();
    await vi.waitFor(() => expect(host.control.touched).toBe(true));
  });

  it('is disabled together with the form control', async () => {
    host.control.disable();
    await fixture.whenStable();
    expect(toggle('form').disabled).toBe(true);

    toggle('form').click();
    expect(host.control.value).toBe(true);

    host.control.enable();
    await fixture.whenStable();
    expect(toggle('form').disabled).toBe(false);
  });

  it('emits checkedChange without a form', async () => {
    toggle('plain').click();
    await fixture.whenStable();
    toggle('plain').click();
    await fixture.whenStable();
    expect(host.changes).toEqual([true, false]);
  });

  it('ignores clicks when the disabled input is set', async () => {
    host.disabled.set(true);
    await fixture.whenStable();
    toggle('plain').click();
    expect(host.changes).toEqual([]);
    expect(isOn('plain')).toBe(false);
  });

  it('passes the label to the button', () => {
    expect(toggle('form').getAttribute('aria-label')).toBe('У формі');
  });
});
