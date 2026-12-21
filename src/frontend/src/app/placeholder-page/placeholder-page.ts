import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';

/** Stands in for a screen that isn't built yet. Shows the route's title. */
@Component({
  selector: 'app-placeholder-page',
  host: { class: 'flex flex-col gap-2' },
  template: `
    <h1 class="font-display text-2xl font-semibold tracking-tight">{{ title() }}</h1>
    <p class="text-muted-foreground">Ця сторінка ще в розробці.</p>
  `,
})
export class PlaceholderPage {
  protected readonly title = toSignal(inject(ActivatedRoute).title);
}
