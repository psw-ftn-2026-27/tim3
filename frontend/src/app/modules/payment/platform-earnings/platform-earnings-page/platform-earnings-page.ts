import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PlatformEarningsDto } from '../../api/payment-api-types';

const EARNINGS_URL = '/api/payment/platform-earnings';

@Component({
  selector: 'app-platform-earnings-page',
  imports: [RouterLink],
  templateUrl: './platform-earnings-page.html',
  styleUrl: './platform-earnings-page.scss',
})
export class PlatformEarningsPage {
  protected readonly earnings = httpResource<PlatformEarningsDto>(() => EARNINGS_URL);
  protected readonly earningsErrorStatus = computed(() => {
    const failure = this.earnings.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected ec(amount: number): string {
    return `${amount.toLocaleString('en-GB')} EC`;
  }
}
