import { Component, computed, input } from '@angular/core';
import { FunnelDto } from '../../../shared/api/administration';

const NO_DATA = 'No data yet';

// The tours purchased in a period, followed to their start and completion. It is shown only when
// there is at least one purchase.
@Component({
  selector: 'app-funnel',
  styleUrl: './funnel.scss',
  templateUrl: './funnel.html',
})
export class Funnel {
  readonly funnel = input.required<FunnelDto>();

  // Every step after the first one has the transition that leads to it.
  protected readonly steps = computed(() => {
    const funnel = this.funnel();
    return [
      { label: 'Purchased tours', count: funnel.purchased, transition: null },
      {
        label: 'Started tours',
        count: funnel.started,
        transition: {
          text: this.percentText(funnel.startedPercent, 'of purchased tours were started'),
          biggestLoss: funnel.biggestLoss === 'PurchaseToStart',
        },
      },
      {
        label: 'Completed tours',
        count: funnel.completed,
        transition: {
          text: this.percentText(funnel.completedPercent, 'of started tours were completed'),
          biggestLoss: funnel.biggestLoss === 'StartToCompletion',
        },
      },
    ];
  });

  // The bar of a step, in percent of the bar of the purchased tours.
  protected barWidth(count: number): number {
    return (count / this.funnel().purchased) * 100;
  }

  protected formatNumber(value: number): string {
    return value.toLocaleString('en');
  }

  // The server sends the average in hours, and null when it cannot be calculated.
  protected duration(hours: number | null): string {
    if (hours === null) {
      return NO_DATA;
    }
    if (hours < 1) {
      return 'less than 1 h';
    }
    const wholeHours = Math.round(hours);
    const days = Math.floor(wholeHours / 24);
    const restHours = wholeHours % 24;
    return days === 0 ? `${restHours} h` : `${days} d ${restHours} h`;
  }

  private percentText(percent: number | null, meaning: string): string {
    return percent === null ? NO_DATA : `${Math.round(percent)}% ${meaning}`;
  }
}
