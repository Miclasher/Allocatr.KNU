import { Component, computed, input } from '@angular/core';
import { HlmBadgeImports } from '@spartan-ng/helm/badge';
import { StageDto } from '../../core/api/models';
import { stageStatusLabels, stageTypeLabels } from '../../core/i18n/labels';
import { byOrder, stageDates, stageSummary } from './stage-summary';

/** The campaign's stages under the header, with the open ones and their deadline. */
@Component({
  selector: 'app-stage-strip',
  imports: [HlmBadgeImports],
  templateUrl: './stage-strip.html',
  styles: `
    .open-bar {
      background: repeating-linear-gradient(
        -45deg,
        var(--primary) 0 6px,
        color-mix(in oklch, var(--primary) 75%, white) 6px 12px
      );
      background-size: 17px 17px;
      animation: move 1.2s linear infinite;
    }
    @keyframes move {
      to {
        background-position: 17px 0;
      }
    }
    @media (prefers-reduced-motion: reduce) {
      .open-bar {
        animation: none;
      }
    }
  `,
})
export class StageStrip {
  readonly stages = input.required<StageDto[]>();

  protected readonly summary = computed(() => stageSummary(this.stages(), Date.now()));

  protected readonly rail = computed(() =>
    byOrder(this.stages()).map((stage, index) => ({
      id: stage.id,
      number: String(index + 1).padStart(2, '0'),
      label: stageTypeLabels[stage.type].label,
      status: stage.status,
      statusLabel: stageStatusLabels[stage.status].label,
      dates: stageDates(stage),
    })),
  );
}
