import { Routes } from '@angular/router';
import { BundleList } from './bundle-catalog/bundle-list/bundle-list';
import { BundlePreview } from './bundle-catalog/bundle-preview/bundle-preview';
import { BundleBuilder } from './bundle-authoring/bundle-builder/bundle-builder';
import { BundleDetails } from './bundle-authoring/bundle-details/bundle-details';
import { MyBundles } from './bundle-authoring/my-bundles/my-bundles';
import { MyCoupons } from './coupon-authoring/my-coupons/my-coupons';
import { GiftCards } from './gift-card-purchasing/gift-cards/gift-cards';
import { PaymentHome } from './own-wallet/payment-home/payment-home';
import { CartPage } from './shopping-cart/cart-page/cart-page';

export const paymentRoutes: Routes = [
  { path: 'bundles/manage/create', component: BundleBuilder },
  { path: 'bundles/manage/:bundleId/edit', component: BundleBuilder },
  { path: 'bundles/manage/:bundleId', component: BundleDetails },
  { path: 'bundles/manage', component: MyBundles },
  { path: 'bundles/:bundleId', component: BundlePreview },
  { path: 'bundles', component: BundleList },
  { path: 'cart', component: CartPage },
  { path: '', component: PaymentHome },
  { path: 'gift-cards', component: GiftCards },
  { path: 'coupons', component: MyCoupons },
];
