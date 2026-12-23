import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { TrialAnalyticsDto } from '../../api/payment-api-types';

const ANALYTICS_URL = '/api/payment/trials/analytics';

@Component({
  selector: 'app-trial-analytics-page',
  imports: [RouterLink],
  templateUrl: './trial-analytics-page.html',
  styleUrl: './trial-analytics-page.scss',
})
export class TrialAnalyticsPage {
  private readonly auth = inject(Auth);

  // The tour whose page the author came from, from the address (?tourId=).
  readonly tourId = input<string>();

  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  protected readonly analytics = httpResource<TrialAnalyticsDto>(() => ANALYTICS_URL);
  protected readonly analyticsErrorStatus = computed(() => {
    const failure = this.analytics.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The server sends the rate from 0 to 1, and null when no trial has ended yet.
  protected percent(rate: number | null): string {
    return rate === null ? '—' : `${Math.round(rate * 100)} %`;
  }

  // The server sends the average in hours, and null when no trial was converted.
  protected duration(hours: number | null): string {
    if (hours === null) {
      return '—';
    }
    if (hours < 1) {
      return 'less than 1 h';
    }
    const wholeHours = Math.round(hours);
    const days = Math.floor(wholeHours / 24);
    const restHours = wholeHours % 24;
    return days === 0 ? `${restHours} h` : `${days} d ${restHours} h`;
  }
}
