import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { SubscriptionDto, SubscriptionTier, WalletDto } from '../../api/payment-api-types';
import { TierIllustration } from '../tier-illustration/tier-illustration';
import { SUBSCRIPTION_URL, TourSubscription } from '../tour-subscription';

// What the open question in a card asks: to subscribe, to cancel, or to switch at the renewal.
interface Question {
  kind: 'subscribe' | 'cancel' | 'switch';
  tier: SubscriptionTier;
}

@Component({
  selector: 'app-subscription-page',
  imports: [RouterLink, TierIllustration],
  templateUrl: './subscription-page.html',
  styleUrl: './subscription-page.scss',
})
export class SubscriptionPage {
  private readonly tourSubscription = inject(TourSubscription);

  protected readonly subscription = httpResource<SubscriptionDto>(() => SUBSCRIPTION_URL);
  protected readonly wallet = httpResource<WalletDto>(() => '/api/payment/wallet/me?pageSize=1');
  protected readonly errorStatus = computed(() => {
    const failure = this.subscription.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // A buyer without a wallet has 0 EC.
  protected readonly balance = computed(() =>
    this.wallet.hasValue() ? this.wallet.value().balance : 0,
  );

  protected readonly question = signal<Question | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);

  protected readonly paidTiers: SubscriptionTier[] = ['Rare', 'Epic'];
  protected readonly rareIncludes = [
    'Everything in Free',
    '30% off every tour and bundle in the cart',
    'Coupons still apply where they save more',
  ];
  protected readonly epicIncludes = [
    'Every tour open, with no purchase',
    'Start any tour straight from its page',
    'Your cart and purchases stay as they are',
  ];
  protected readonly freeIncludes = [
    'Buy tours and bundles one by one',
    'Try a tour before you buy it',
    'Send and receive gift cards',
  ];

  protected priceOf(current: SubscriptionDto, tier: SubscriptionTier): number {
    return tier === 'Rare' ? current.rareInEc : current.epicInEc;
  }

  protected date(iso: string): string {
    return new Date(iso).toLocaleDateString('en-GB', { dateStyle: 'long' });
  }

  protected ask(kind: Question['kind'], tier: SubscriptionTier): void {
    this.question.set({ kind, tier });
    this.error.set(null);
    this.success.set(null);
    focusElement(`question-${tier}`);
  }

  protected isAsked(kind: Question['kind'], tier: SubscriptionTier): boolean {
    const question = this.question();
    return question?.kind === kind && question.tier === tier;
  }

  protected close(): void {
    this.question.set(null);
    this.error.set(null);
  }

  // The price the buyer saw goes with the request, so a price changed in the meantime is refused.
  protected async subscribe(current: SubscriptionDto, tier: SubscriptionTier): Promise<void> {
    const seenPriceInEc = this.priceOf(current, tier);
    await this.run(
      () => this.tourSubscription.subscribe({ tier, seenPriceInEc }),
      tier === 'Epic'
        ? 'You are on Epic. Every tour is open to you now.'
        : 'You are on Rare. Your cart shows the discounted prices now.',
      'Could not start the subscription.',
    );
  }

  protected async cancel(): Promise<void> {
    await this.run(
      () => this.tourSubscription.cancel(),
      'Your subscription is cancelled. It stays valid until the end of the period.',
      'Could not cancel the subscription.',
    );
  }

  protected async resume(): Promise<void> {
    await this.run(
      () => this.tourSubscription.resume(),
      'Your subscription renews again.',
      'Could not resume the subscription.',
    );
  }

  protected async chooseNextTier(tier: SubscriptionTier): Promise<void> {
    await this.run(
      () => this.tourSubscription.chooseNextTier({ tier }),
      `The next period is ${tier}.`,
      'Could not change the next tier.',
    );
  }

  private async run(command: () => Promise<void>, done: string, failed: string): Promise<void> {
    if (this.pending()) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    this.success.set(null);
    try {
      await command();
      this.question.set(null);
      this.success.set(done);
      this.subscription.reload();
      this.wallet.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, failed));
    } finally {
      this.pending.set(false);
    }
  }
}
