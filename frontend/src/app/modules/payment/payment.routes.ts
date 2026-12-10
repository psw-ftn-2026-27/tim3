import { Routes } from '@angular/router';
import { MyCoupons } from './coupon-authoring/my-coupons/my-coupons';
import { GiftCards } from './gift-card-purchasing/gift-cards/gift-cards';
import { PaymentHome } from './own-wallet/payment-home/payment-home';
import { CartPage } from './shopping-cart/cart-page/cart-page';
import { TrialPage } from './tour-trial/trial-page/trial-page';
import { TrialAnalyticsPage } from './trial-analytics/trial-analytics-page/trial-analytics-page';

export const paymentRoutes: Routes = [
  { path: 'cart', component: CartPage },
  { path: '', component: PaymentHome },
  { path: 'gift-cards', component: GiftCards },
  { path: 'coupons', component: MyCoupons },
  { path: 'trial', component: TrialPage },
  { path: 'trial-analytics', component: TrialAnalyticsPage },
];
