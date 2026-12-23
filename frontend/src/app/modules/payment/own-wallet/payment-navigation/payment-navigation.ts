import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

export type PaymentPage = 'wallet' | 'gift-cards' | 'purchased-bundles';

// The pages about the user's own money and purchases. The cart is in the header; the bundle
// catalog and the author's pages are in the Tours menu (core/header).
@Component({
  selector: 'app-payment-navigation',
  imports: [RouterLink],
  templateUrl: './payment-navigation.html',
  styleUrl: './payment-navigation.scss',
})
export class PaymentNavigation {
  readonly current = input.required<PaymentPage>();

  protected readonly pages: { page: PaymentPage; label: string; link: string }[] = [
    { page: 'wallet', label: 'My wallet', link: '/payment' },
    { page: 'gift-cards', label: 'Gift cards', link: '/payment/gift-cards' },
    { page: 'purchased-bundles', label: 'Purchased bundles', link: '/payment/bundles/purchased' },
  ];
}
