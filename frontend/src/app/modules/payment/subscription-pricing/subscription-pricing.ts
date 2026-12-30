import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SubscriptionPricesDto } from '../api/payment-api-types';

export const SUBSCRIPTION_PRICES_URL = '/api/payment/subscription-prices';

@Injectable({ providedIn: 'root' })
export class SubscriptionPricing {
  private readonly http = inject(HttpClient);

  async changePrices(dto: SubscriptionPricesDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(SUBSCRIPTION_PRICES_URL, dto));
  }
}
