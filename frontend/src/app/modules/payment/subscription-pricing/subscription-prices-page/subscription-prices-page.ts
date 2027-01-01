import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { SubscriptionPricesDto } from '../../api/payment-api-types';
import { SubscriptionPricesForm } from '../subscription-prices-form/subscription-prices-form';
import { SUBSCRIPTION_PRICES_URL, SubscriptionPricing } from '../subscription-pricing';

@Component({
  selector: 'app-subscription-prices-page',
  imports: [RouterLink, SubscriptionPricesForm],
  templateUrl: './subscription-prices-page.html',
  styleUrl: './subscription-prices-page.scss',
})
export class SubscriptionPricesPage {
  private readonly subscriptionPricing = inject(SubscriptionPricing);

  protected readonly prices = httpResource<SubscriptionPricesDto>(() => SUBSCRIPTION_PRICES_URL);
  protected readonly errorStatus = computed(() => {
    const failure = this.prices.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);

  protected async save(dto: SubscriptionPricesDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.success.set(null);
    try {
      await this.subscriptionPricing.changePrices(dto);
      this.success.set('Saved. Subscribers pay the new prices from their next renewal.');
      this.prices.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the prices.'));
    } finally {
      this.pending.set(false);
    }
  }
}
