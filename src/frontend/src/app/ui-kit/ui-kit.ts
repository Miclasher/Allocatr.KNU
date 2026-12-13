import { DOCUMENT, Component, effect, inject, signal } from '@angular/core';
import { toast } from '@spartan-ng/brain/sonner';
import { HlmBadgeImports } from '@spartan-ng/helm/badge';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmCardImports } from '@spartan-ng/helm/card';
import { HlmCommandImports } from '@spartan-ng/helm/command';
import { HlmDialogImports } from '@spartan-ng/helm/dialog';
import { HlmDropdownMenuImports } from '@spartan-ng/helm/dropdown-menu';
import { HlmInputImports } from '@spartan-ng/helm/input';
import { HlmLabelImports } from '@spartan-ng/helm/label';
import { HlmToasterImports } from '@spartan-ng/helm/sonner';
import { HlmSwitchImports } from '@spartan-ng/helm/switch';
import { HlmTableImports } from '@spartan-ng/helm/table';
import { HlmTabsImports } from '@spartan-ng/helm/tabs';
import { HlmTooltipImports } from '@spartan-ng/helm/tooltip';

/** Demo of the design tokens and spartan/ui components, at `/ui-kit`. */
@Component({
  selector: 'app-ui-kit',
  imports: [
    HlmBadgeImports,
    HlmButtonImports,
    HlmCardImports,
    HlmCommandImports,
    HlmDialogImports,
    HlmDropdownMenuImports,
    HlmInputImports,
    HlmLabelImports,
    HlmSwitchImports,
    HlmTableImports,
    HlmTabsImports,
    HlmToasterImports,
    HlmTooltipImports,
  ],
  templateUrl: './ui-kit.html',
})
export class UiKit {
  private readonly root = inject(DOCUMENT).documentElement;

  protected readonly dark = signal(this.root.classList.contains('dark'));

  // Full class names: Tailwind only generates the classes it finds in the source.
  protected readonly tokens = [
    { name: 'background', swatch: 'bg-background' },
    { name: 'foreground', swatch: 'bg-foreground' },
    { name: 'primary', swatch: 'bg-primary' },
    { name: 'primary-soft', swatch: 'bg-primary-soft' },
    { name: 'muted', swatch: 'bg-muted' },
    { name: 'border', swatch: 'bg-border' },
    { name: 'success', swatch: 'bg-success' },
    { name: 'warning', swatch: 'bg-warning' },
  ];

  protected readonly supervisors = [
    { name: 'Андрій Мельник', department: 'ІПС', slots: '3 з 5' },
    { name: 'Ірина Савчук', department: 'ОМ', slots: '1 з 4' },
  ];

  protected readonly screens = ['Мій розподіл', 'Пошук керівника', 'Пріоритети'];

  constructor() {
    effect(() => this.root.classList.toggle('dark', this.dark()));
  }

  protected showToast(): void {
    toast.success('Список подано', { description: 'Керівник отримає вашу заявку.' });
  }
}
