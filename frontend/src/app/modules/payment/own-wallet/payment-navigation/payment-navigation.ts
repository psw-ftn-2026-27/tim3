import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

export type PaymentPage =
  | 'wallet'
  | 'cart'
  | 'gift-cards'
  | 'coupons'
  | 'trial-analytics'
  | 'bundles'
  | 'bundle-catalog'
  | 'purchased-bundles';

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
    { page: 'cart', label: 'Cart', link: '/payment/cart' },
    { page: 'gift-cards', label: 'Gift cards', link: '/payment/gift-cards' },
    { page: 'coupons', label: 'My coupons', link: '/payment/coupons' },
    { page: 'trial-analytics', label: 'Analitika proba', link: '/payment/trial-analytics' },
    { page: 'bundles', label: 'My Bundles', link: '/payment/bundles/manage' },
    { page: 'bundle-catalog', label: 'Bundle Catalog', link: '/payment/bundles' },
    { page: 'purchased-bundles', label: 'Purchased Bundles', link: '/payment/bundles/purchased' },
  ];
}
