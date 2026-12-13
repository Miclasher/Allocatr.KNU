import { OverlayContainer } from '@angular/cdk/overlay';
import { ApplicationRef, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { injectBrnDialogContext } from '@spartan-ng/brain/dialog';
import { HlmDialogImports } from '../index';
import { HlmDialogService } from './hlm-dialog.service';

@Component({ template: `<p>Студент: {{ context.name }}</p>` })
class Body {
  readonly context = injectBrnDialogContext<{ name: string }>();
}

@Component({
  imports: [HlmDialogImports],
  template: `
    <hlm-dialog>
      <button hlmDialogTrigger>Відкрити</button>
      <hlm-dialog-content *hlmDialogPortal="let ctx">
        <h2 hlmDialogTitle>Заголовок</h2>
        <p hlmDialogDescription>Опис</p>
      </hlm-dialog-content>
    </hlm-dialog>
  `,
})
class Host {}

describe('HlmDialog', () => {
  const dialog = () =>
    TestBed.inject(OverlayContainer)
      .getContainerElement()
      .querySelector<HTMLElement>('[role="dialog"]');
  const stable = () => TestBed.inject(ApplicationRef).whenStable();

  it('labels the dialog by its title and closes with the close button', async () => {
    const fixture = TestBed.createComponent(Host);
    await stable();
    (fixture.nativeElement as HTMLElement).querySelector('button')!.click();
    await stable();

    const labelledBy = dialog()!.getAttribute('aria-labelledby')!;
    expect(document.getElementById(labelledBy)?.textContent).toBe('Заголовок');

    const close = dialog()!.querySelector<HTMLElement>('[data-slot="dialog-close"]')!;
    expect(close.textContent).toContain('Закрити');
    close.click();
    await vi.waitFor(() => expect(dialog()).toBeNull());
  });

  it('opens a component through the service and returns its result', async () => {
    const ref = TestBed.inject(HlmDialogService).open<string>(Body, {
      context: { name: 'Марія' },
      contentClass: 'max-w-xl',
      closeLabel: 'Згорнути',
    });
    const results: (string | undefined)[] = [];
    ref.closed$.subscribe((result) => results.push(result));
    await stable();

    expect(dialog()!.textContent).toContain('Студент: Марія');
    expect(dialog()!.textContent).toContain('Згорнути');
    expect(dialog()!.querySelector('hlm-dialog-content')!.classList).toContain('max-w-xl');

    ref.close('готово');
    await vi.waitFor(() => expect(results).toEqual(['готово']));
  });

  it('hides the close button when asked', async () => {
    TestBed.inject(HlmDialogService).open(Body, {
      context: { name: 'Марія' },
      showCloseButton: false,
    });
    await stable();
    expect(dialog()!.querySelector('[data-slot="dialog-close"]')).toBeNull();
  });
});
