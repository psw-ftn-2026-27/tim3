import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { WalletTransactionDto } from '../../api/payment-api-types';

@Component({
  selector: 'app-wallet-history',
  imports: [RouterLink],
  templateUrl: './wallet-history.html',
  styleUrl: './wallet-history.scss',
})
export class WalletHistory {
  readonly transactions = input.required<WalletTransactionDto[]>();
  readonly recipient = input<string | null>(null);
  readonly reversalId = input<string | null>(null);
  readonly showTourLinks = input(false);
  readonly disabled = input(false);

  readonly requestReversal = output<string>();
  readonly confirmReversal = output<void>();
  readonly dismissReversal = output<void>();

  private reversalButton: HTMLButtonElement | null = null;

  protected kindLabel(transaction: WalletTransactionDto): string {
    switch (transaction.kind) {
      case 'Deposit':
        return 'Deposit';
      case 'Reversal':
        return 'Deposit reversal';
      case 'Purchase':
        return transaction.bundleId ? 'Bundle purchase' : 'Tour purchase';
      case 'GiftCardPurchase':
        return 'Gift card purchase';
      case 'PartnerCommission':
        return 'Partner commission';
      case 'SaleEarnings':
        return transaction.bundleId ? 'Bundle sale' : 'Tour sale';
      case 'SubscriptionPayment':
        return `Subscription · ${transaction.subscriptionTier}`;
      case 'SubscriptionEarnings':
        return 'Epic earnings';
    }
  }

  protected day(iso: string): string {
    return new Date(iso).toLocaleDateString('en-GB', { day: 'numeric', month: 'short' });
  }

  protected date(iso: string): string {
    return new Date(iso).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
  }

  protected openReversal(event: Event, depositId: string): void {
    const button = event.currentTarget;
    if (button instanceof HTMLButtonElement) {
      this.reversalButton = button;
    }
    this.requestReversal.emit(depositId);
  }

  protected closeReversal(): void {
    this.dismissReversal.emit();
    this.reversalButton?.focus();
  }
}
