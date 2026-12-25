import { Component, computed, input, output } from '@angular/core';
import { MetricDto } from '../../../shared/api/administration';

// One business figure. The metric is null while it is loading and when its data is unavailable.
export interface Indicator {
  label: string;
  unit: string;
  metric: MetricDto | null;
  loading: boolean;
}

@Component({
  selector: 'app-indicator-card',
  styleUrl: './indicator-card.scss',
  templateUrl: './indicator-card.html',
})
export class IndicatorCard {
  readonly indicator = input.required<Indicator>();
  readonly selected = input(false);

  readonly chosen = output<void>();

  // The change as a whole percentage, or null when the comparison is not possible.
  protected readonly change = computed(() => {
    const percent = this.indicator().metric?.changePercent ?? null;
    return percent === null ? null : Math.round(percent);
  });

  protected formatNumber(value: number): string {
    return value.toLocaleString('en');
  }
}
