import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, max, maxLength, min, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { Analytics } from '../../../../shared/analytics/analytics';
import { PageResult } from '../../../../shared/api/page-result';
import { focusElement } from '../../../../shared/util/focus-element';
import {
  PurchasedGiftCardDto,
  ReceivedGiftCardDto,
  RecipientDto,
  WalletDto,
} from '../../api/payment-api-types';
import { PaymentNavigation } from '../../own-wallet/payment-navigation/payment-navigation';
import { WalletPagination } from '../../own-wallet/wallet-pagination/wallet-pagination';
import { GiftCardPurchasing } from '../gift-card-purchasing';
import { GiftCardLoadError } from '../gift-card-load-error/gift-card-load-error';
import { PurchasedGiftCardList } from '../purchased-gift-card-list/purchased-gift-card-list';
import { ReceivedGiftCardList } from '../received-gift-card-list/received-gift-card-list';
import { RecipientList } from '../recipient-list/recipient-list';

const BASE_URL = '/api/payment/gift-cards';
const WALLET_URL = '/api/payment/wallet/me';
const MIN_GIFT_CARD_AMOUNT = 10;
const MAX_GIFT_CARD_AMOUNT = 1000;
const MAX_MESSAGE_LENGTH = 200;
const UNEXPECTED_ERROR = 'Could not buy the gift card. Try again.';

@Component({
  imports: [
    FormField,
    GiftCardLoadError,
    PaymentNavigation,
    PurchasedGiftCardList,
    ReceivedGiftCardList,
    RecipientList,
    RouterLink,
    WalletPagination,
  ],
  selector: 'app-gift-cards',
  templateUrl: './gift-cards.html',
  styleUrl: './gift-cards.scss',
})
export class GiftCards {
  protected readonly auth = inject(Auth);
  private readonly purchasing = inject(GiftCardPurchasing);
  private readonly analytics = inject(Analytics);

  protected readonly recipientsPageSize = 20;
  protected readonly purchasedPageSize = 10;
  protected readonly purchasedPage = signal(1);
  protected readonly receivedPageSize = 10;
  protected readonly receivedPage = signal(1);
  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );
  protected readonly showForm = signal(false);
  protected readonly selectedRecipient = signal<RecipientDto | null>(null);
  protected readonly pending = signal(false);
  protected readonly buyError = signal<string | null>(null);
  protected readonly confirmation = signal<string | null>(null);

  private readonly searchText = signal<string | null>(null);
  protected readonly searchForm = form(signal({ text: '' }));

  protected readonly wallet = httpResource<WalletDto>(() =>
    this.isExplorer() ? WALLET_URL : undefined,
  );
  protected readonly needsWallet = computed(() => {
    const failure = this.wallet.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });
  protected readonly balance = computed(() => {
    if (this.needsWallet()) {
      return 0;
    }
    return this.wallet.hasValue() ? this.wallet.value().balance : null;
  });
  protected readonly maxAmount = computed(() =>
    Math.min(MAX_GIFT_CARD_AMOUNT, this.balance() ?? 0),
  );
  protected readonly canBuy = computed(() => this.maxAmount() >= MIN_GIFT_CARD_AMOUNT);

  protected readonly buyForm = form(
    signal<{ amount: number | null; message: string }>({ amount: null, message: '' }),
    (path) => {
      required(path.amount, { message: 'Enter an amount in EC.' });
      min(path.amount, MIN_GIFT_CARD_AMOUNT, { message: 'Enter at least 10 EC.' });
      max(path.amount, () => this.maxAmount(), {
        message: 'The amount exceeds the allowed maximum.',
      });
      validate(path.amount, ({ value }) => {
        const amount = value();
        return amount === null || Number.isInteger(amount)
          ? null
          : { kind: 'integer', message: 'Enter a whole number of EC.' };
      });
      maxLength(path.message, MAX_MESSAGE_LENGTH, {
        message: 'The message can be up to 200 characters.',
      });
    },
  );

  // What the user was asked about. Another recipient or amount makes it another question, so the
  // open one closes.
  private readonly asked = signal<{ recipientId: string; amount: number } | null>(null);
  protected readonly confirming = computed(() => {
    const asked = this.asked();
    return (
      asked !== null &&
      asked.recipientId === this.selectedRecipient()?.userId &&
      asked.amount === this.buyForm.amount().value()
    );
  });

  protected readonly purchased = httpResource<PageResult<PurchasedGiftCardDto>>(() =>
    this.isExplorer()
      ? `${BASE_URL}/purchased?page=${this.purchasedPage()}&pageSize=${this.purchasedPageSize}`
      : undefined,
  );

  protected readonly received = httpResource<PageResult<ReceivedGiftCardDto>>(() =>
    this.isExplorer()
      ? `${BASE_URL}/received?page=${this.receivedPage()}&pageSize=${this.receivedPageSize}`
      : undefined,
  );

  protected readonly recipients = httpResource<PageResult<RecipientDto>>(() => {
    const text = this.searchText();
    return this.isExplorer() && this.showForm() && text !== null
      ? `${BASE_URL}/recipients?text=${encodeURIComponent(text)}&page=1&pageSize=${this.recipientsPageSize}`
      : undefined;
  });

  protected readonly writeBlocked = computed(
    () => this.pending() || this.wallet.isLoading() || this.purchased.isLoading(),
  );

  protected openForm(): void {
    this.confirmation.set(null);
    this.buyError.set(null);
    this.showForm.set(true);
    this.focusPurchaseTitle();
  }

  protected search(event: Event): void {
    event.preventDefault();
    if (this.pending()) {
      return;
    }
    this.searchText.set(this.searchForm.text().value().trim());
  }

  protected selectRecipient(recipient: RecipientDto): void {
    if (this.pending()) {
      return;
    }
    this.buyError.set(null);
    this.selectedRecipient.set(recipient);
  }

  // Spending EC cannot be undone, so the page asks first.
  protected askToBuy(event: Event): void {
    event.preventDefault();
    const recipient = this.selectedRecipient();
    const amount = this.buyForm.amount().value();
    if (
      this.writeBlocked() ||
      !this.canBuy() ||
      !recipient ||
      amount === null ||
      !this.buyForm().valid()
    ) {
      return;
    }
    this.buyError.set(null);
    this.asked.set({ recipientId: recipient.userId, amount });
    focusElement('confirm-gift-card');
  }

  protected cancelBuying(): void {
    this.asked.set(null);
    focusElement('buy-gift-card');
  }

  protected async buy(): Promise<void> {
    const recipient = this.selectedRecipient();
    const amount = this.buyForm.amount().value();
    if (
      this.writeBlocked() ||
      !this.canBuy() ||
      !recipient ||
      amount === null ||
      !this.buyForm().valid()
    ) {
      return;
    }
    const message = this.buyForm.message().value().trim();
    this.pending.set(true);
    this.buyError.set(null);
    this.confirmation.set(null);
    try {
      await this.purchasing.buy({
        recipientId: recipient.userId,
        amount,
        message: message === '' ? null : message,
      });
      this.analytics.record('gift_card_purchased', { amount });
      this.closeForm();
      this.confirmation.set(`Purchased a ${amount} EC gift card for ${recipient.displayName}.`);
      this.purchasedPage.set(1);
      this.purchased.reload();
      this.wallet.reload();
    } catch (failure) {
      this.asked.set(null);
      this.buyError.set(this.buyErrorMessage(failure));
    } finally {
      this.pending.set(false);
    }
  }

  private buyErrorMessage(failure: unknown): string {
    if (failure instanceof HttpErrorResponse && failure.status === 404) {
      this.selectedRecipient.set(null);
      return 'The selected user is not available. Choose another recipient.';
    }
    if (failure instanceof HttpErrorResponse && failure.status === 400) {
      // The form already keeps the amount within the shown balance, so a rejection here means
      // the wallet changed in the meantime, for example through a purchase in another tab.
      this.wallet.reload();
      return 'Your wallet balance changed before the purchase completed. Check your current balance and try again.';
    }
    return UNEXPECTED_ERROR;
  }

  protected closeForm(): void {
    this.focusPurchaseTitle();
    this.buyError.set(null);
    this.showForm.set(false);
    this.asked.set(null);
    this.selectedRecipient.set(null);
    this.searchText.set(null);
    this.searchForm().reset({ text: '' });
    this.buyForm().reset({ amount: null, message: '' });
  }

  private focusPurchaseTitle(): void {
    document.getElementById('buy-gift-card-title')?.focus();
  }
}
