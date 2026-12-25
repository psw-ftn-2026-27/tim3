import { Component, computed, input } from '@angular/core';
import { MetricPartDto } from '../../../shared/api/administration';

const MAX_DATE_LABELS = 4;
const SCALE_STEPS = 4;

// A bar for each part of the period, a day or a week.
@Component({
  selector: 'app-indicator-chart',
  styleUrl: './indicator-chart.scss',
  templateUrl: './indicator-chart.html',
})
export class IndicatorChart {
  readonly label = input.required<string>();
  readonly unit = input('');
  readonly parts = input.required<MetricPartDto[]>();

  // Every part of a longer period is a week; only the last one may be shorter.
  protected readonly partName = computed(() => {
    const first = this.parts()[0];
    return first.from === first.to ? 'day' : 'week';
  });

  private readonly highest = computed(() => Math.max(...this.parts().map((part) => part.value)));
  protected readonly highestText = computed(
    () => `Highest ${this.partName()}: ${this.highest().toLocaleString('en')}${this.unit()}`,
  );

  // What a screen reader says instead of the picture.
  protected readonly description = computed(() => {
    const parts = this.parts();
    const from = this.formatDate(parts[0].from, true);
    const to = this.formatDate(parts[parts.length - 1].to, true);
    return `${this.label()} by ${this.partName()}, ${from} – ${to}. ${this.highestText()}.`;
  });

  // Only every few bars have a date below them, so the dates do not overlap. Each one stands
  // under the middle of its bar, in percent of the chart's width.
  protected readonly dateLabels = computed(() => {
    const parts = this.parts();
    const step = Math.ceil(parts.length / MAX_DATE_LABELS);
    const withYear = parts[0].from.slice(0, 4) !== parts[parts.length - 1].to.slice(0, 4);
    return parts
      .map((part, index) => ({
        text: this.formatDate(part.from, withYear),
        position: ((index + 0.5) / parts.length) * 100,
      }))
      .filter((_, index) => index % step === 0);
  });

  // The step between two lines of the scale is a round number and at least 1. So the scale goes
  // to 4 or more, and a day with a single sale does not look like a very good day.
  private readonly scaleStep = computed(() => {
    const step = Math.max(this.highest() / SCALE_STEPS, 1);
    const magnitude = 10 ** Math.floor(Math.log10(step));
    return Math.ceil(step / magnitude) * magnitude;
  });

  // The lines of the scale from 0 up, each with its height in percent.
  protected readonly scaleLines = computed(() =>
    Array.from({ length: SCALE_STEPS + 1 }, (_, index) => ({
      text: (index * this.scaleStep()).toLocaleString('en'),
      height: (index / SCALE_STEPS) * 100,
    })),
  );

  protected barHeight(value: number): number {
    return (value / (this.scaleStep() * SCALE_STEPS)) * 100;
  }

  // The exact value of a bar, shown when the mouse is over it.
  protected barText(part: MetricPartDto): string {
    return `${this.formatDate(part.from, false)}: ${part.value.toLocaleString('en')}${this.unit()}`;
  }

  private formatDate(date: string, withYear: boolean): string {
    return new Date(date).toLocaleDateString('en', {
      day: 'numeric',
      month: 'short',
      year: withYear ? 'numeric' : undefined,
      timeZone: 'UTC',
    });
  }
}
