import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { EarningsDto } from '../../api/payment-api-types';

const EARNINGS_URL = '/api/payment/earnings';

@Component({
  selector: 'app-earnings-page',
  imports: [RouterLink],
  templateUrl: './earnings-page.html',
  styleUrl: './earnings-page.scss',
})
export class EarningsPage {
  private readonly auth = inject(Auth);

  // The tour whose page the author came from, from the address (?tourId=).
  readonly tourId = input<string>();

  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  protected readonly earnings = httpResource<EarningsDto>(() => EARNINGS_URL);
  protected readonly earningsErrorStatus = computed(() => {
    const failure = this.earnings.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected ec(amount: number | null): string {
    return amount === null ? '—' : `${amount.toLocaleString('en-GB')} EC`;
  }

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
