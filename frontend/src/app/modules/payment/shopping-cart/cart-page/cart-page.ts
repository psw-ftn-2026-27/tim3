import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, DestroyRef, effect, inject, input, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { Analytics } from '../../../../shared/analytics/analytics';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  CouponNotAppliedReason,
  GiftCardForCartDto,
  GiftCardNotAppliedReason,
  OrderItemDto,
  ProductForCartDto,
  ShoppingCartDto,
  SubscriptionDto,
  WalletDto,
} from '../../api/payment-api-types';
import { CART_URL, ShoppingCart } from '../shopping-cart';

@Component({
  selector: 'app-cart-page',
  imports: [FormField, RouterLink],
  templateUrl: './cart-page.html',
  styleUrl: './cart-page.scss',
})
export class CartPage {
  private readonly shoppingCart = inject(ShoppingCart);
  private readonly analytics = inject(Analytics);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(Auth);

  readonly tourId = input<string>();

  protected readonly canViewCart = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );
  protected readonly cart = httpResource<ShoppingCartDto>(() =>
    this.canViewCart() ? CART_URL : undefined,
  );
  protected readonly wallet = httpResource<WalletDto>(() =>
    this.canViewCart() ? '/api/payment/wallet/me?pageSize=1' : undefined,
  );
  // The tier decides the Epic note and the offer; the Rare discount itself comes with the cart.
  protected readonly subscription = httpResource<SubscriptionDto>(() =>
    this.canViewCart() ? '/api/payment/subscription' : undefined,
  );
  protected readonly giftCards = httpResource<GiftCardForCartDto[]>(() =>
    this.canViewCart() ? `${CART_URL}/gift-cards` : undefined,
  );
  protected readonly selectedProduct = httpResource<ProductForCartDto>(() => {
    const tourId = this.tourId();
    return this.canViewCart() && tourId
      ? `${CART_URL}/products/${encodeURIComponent(tourId)}`
      : undefined;
  });
  protected readonly cartErrorStatus = computed(() => {
    const error = this.cart.error();
    return error instanceof HttpErrorResponse ? error.status : null;
  });
  protected readonly productErrorStatus = computed(() => {
    const error = this.selectedProduct.error();
    return error instanceof HttpErrorResponse ? error.status : null;
  });
  protected readonly walletErrorStatus = computed(() => {
    const error = this.wallet.error();
    return error instanceof HttpErrorResponse ? error.status : null;
  });
  protected readonly pending = signal(false);
  protected readonly adding = signal(false);
  protected readonly removingProductId = signal<string | null>(null);
  protected readonly cartNotice = signal<string | null>(null);
  protected readonly awaitingSelectedTour = computed(() => {
    const selectedId = this.tourId();
    return (
      !!selectedId &&
      (!this.cart.hasValue() || !this.cart.value().items.some((item) => item.tourId === selectedId))
    );
  });
  private readonly selectedTourReady = computed(
    () => this.awaitingSelectedTour() && this.selectedProduct.hasValue() && this.cart.hasValue(),
  );
  protected readonly purchasing = signal(false);
  // The question before the purchase belongs to the cart it was asked about: any change loads the
  // cart again, and the question closes.
  private readonly askedCart = signal<ShoppingCartDto | null>(null);
  protected readonly confirmingPurchase = computed(
    () => this.cart.hasValue() && this.askedCart() === this.cart.value(),
  );
  protected readonly missingEc = computed(() => {
    if (
      this.cart.isLoading() ||
      this.cart.error() ||
      !this.cart.hasValue() ||
      this.wallet.isLoading() ||
      this.wallet.error() ||
      !this.wallet.hasValue()
    ) {
      return 0;
    }
    return Math.max(0, this.cart.value().totalFromWalletInEc - this.wallet.value().balance);
  });
  protected readonly checkoutBlocked = computed(
    () =>
      this.pending() ||
      this.cart.isLoading() ||
      !!this.cart.error() ||
      !this.cart.hasValue() ||
      this.cart.value().items.length === 0 ||
      this.awaitingSelectedTour() ||
      this.wallet.isLoading() ||
      !!this.wallet.error() ||
      !this.wallet.hasValue() ||
      this.missingEc() > 0,
  );
  protected readonly addError = signal<{ tourId: string; message: string } | null>(null);
  protected readonly removeError = signal<{ productId: string; message: string } | null>(null);
  protected readonly checkoutError = signal<string | null>(null);
  protected readonly receipt = signal<{
    paidFromWallet: number;
    hasBundles: boolean;
    // The tour, when the purchase was exactly one tour.
    tourId: string | null;
  } | null>(null);
  protected readonly showCouponOptions = signal(false);
  protected readonly showGiftCardOptions = signal(false);
  protected readonly applyingCoupon = signal(false);
  protected readonly removingCouponId = signal<string | null>(null);
  protected readonly couponError = signal<string | null>(null);
  protected readonly removeCouponError = signal<{ couponId: string; message: string } | null>(null);
  protected readonly applyingGiftCard = signal(false);
  protected readonly removingGiftCard = signal(false);
  protected readonly giftCardError = signal<string | null>(null);
  protected readonly removeGiftCardError = signal<string | null>(null);

  protected readonly couponForm = form(signal({ code: '' }), (path) => {
    required(path.code, { message: 'Enter a coupon code.' });
  });

  protected readonly giftCardForm = form(signal({ giftCardId: '' }), (path) => {
    required(path.giftCardId, { message: 'Choose a gift card.' });
  });

  // A link with ?tourId= only offers the tour, so the page leads the user to "Add to cart". The
  // button appears when the resources arrive, not after a command, so effect() moves the focus.
  constructor() {
    effect(() => {
      if (this.selectedTourReady()) {
        requestAnimationFrame(() => document.getElementById('add-selected-tour')?.focus());
      }
    });
  }

  protected async add(tourId: string, name: string): Promise<void> {
    if (this.pending() || this.cart.isLoading() || !this.cart.hasValue()) {
      return;
    }
    this.pending.set(true);
    this.adding.set(true);
    this.cartNotice.set(null);
    this.addError.set(null);
    this.checkoutError.set(null);
    try {
      await this.shoppingCart.add(tourId);
      this.focusCartTitle();
      this.cartNotice.set(`“${name}” was added to your cart.`);
      this.cart.reload();
      this.clearTourSelection(tourId);
    } catch (error) {
      this.addError.set({
        tourId,
        message: serverMessage(error, 'Could not add the tour to your cart.'),
      });
    } finally {
      this.adding.set(false);
      this.pending.set(false);
    }
  }

  protected async remove(item: OrderItemDto): Promise<void> {
    if (this.pending() || this.cart.isLoading() || !this.cart.hasValue()) {
      return;
    }
    this.pending.set(true);
    this.removingProductId.set(item.productId);
    this.cartNotice.set(null);
    this.removeError.set(null);
    this.checkoutError.set(null);
    try {
      await this.shoppingCart.removeProduct(item.productId);
      this.focusCartTitle();
      this.cartNotice.set(`“${item.name}” was removed from your cart.`);
      this.cart.reload();
      this.clearTourSelection(item.tourId ?? undefined);
    } catch (error) {
      this.removeError.set({
        productId: item.productId,
        message: serverMessage(error, 'Could not remove the item from your cart.'),
      });
    } finally {
      this.removingProductId.set(null);
      this.pending.set(false);
    }
  }

  protected async enterCoupon(event: Event): Promise<void> {
    event.preventDefault();
    if (
      this.pending() ||
      this.cart.isLoading() ||
      !this.cart.hasValue() ||
      !this.couponForm().valid()
    ) {
      return;
    }
    this.pending.set(true);
    this.applyingCoupon.set(true);
    this.cartNotice.set(null);
    this.couponError.set(null);
    this.removeCouponError.set(null);
    this.checkoutError.set(null);
    try {
      await this.shoppingCart.enterCoupon({ code: this.couponForm.code().value() });
      this.couponForm().reset({ code: '' });
      this.cart.reload();
    } catch (error) {
      this.couponError.set(serverMessage(error, 'Could not apply the coupon.'));
    } finally {
      this.applyingCoupon.set(false);
      this.pending.set(false);
    }
  }

  protected async removeCoupon(couponId: string): Promise<void> {
    if (this.pending() || this.cart.isLoading() || !this.cart.hasValue()) {
      return;
    }
    this.pending.set(true);
    this.removingCouponId.set(couponId);
    this.cartNotice.set(null);
    this.couponError.set(null);
    this.removeCouponError.set(null);
    this.checkoutError.set(null);
    try {
      await this.shoppingCart.removeCoupon(couponId);
      this.cart.reload();
    } catch (error) {
      this.removeCouponError.set({
        couponId,
        message: serverMessage(error, 'Could not remove the coupon.'),
      });
    } finally {
      this.removingCouponId.set(null);
      this.pending.set(false);
    }
  }

  protected notAppliedLabel(reason: CouponNotAppliedReason): string {
    switch (reason) {
      case 'Expired':
        return 'This coupon has expired.';
      case 'AlreadyUsed':
        return 'You have already used this coupon.';
      case 'NoMatchingItem':
        return 'This coupon does not match any item in your cart.';
      case 'BetterCouponApplied':
        return 'A better coupon is already applied to this item.';
      case 'DiscountTooSmall':
        return 'The discount is less than 1 EC.';
      case 'BetterSubscriptionDiscount':
        return 'Your Rare discount is bigger here, so this coupon stays unused.';
    }
  }

  protected async enterGiftCard(event: Event): Promise<void> {
    event.preventDefault();
    if (
      this.pending() ||
      this.cart.isLoading() ||
      !this.cart.hasValue() ||
      !this.giftCardForm().valid()
    ) {
      return;
    }
    this.pending.set(true);
    this.applyingGiftCard.set(true);
    this.cartNotice.set(null);
    this.giftCardError.set(null);
    this.removeGiftCardError.set(null);
    this.checkoutError.set(null);
    try {
      await this.shoppingCart.enterGiftCard(this.giftCardForm.giftCardId().value());
      this.giftCardForm().reset({ giftCardId: '' });
      this.cart.reload();
    } catch (error) {
      this.giftCardError.set(serverMessage(error, 'Could not apply the gift card.'));
    } finally {
      this.applyingGiftCard.set(false);
      this.pending.set(false);
    }
  }

  protected async removeGiftCard(): Promise<void> {
    if (this.pending() || this.cart.isLoading() || !this.cart.hasValue()) {
      return;
    }
    this.pending.set(true);
    this.removingGiftCard.set(true);
    this.cartNotice.set(null);
    this.giftCardError.set(null);
    this.removeGiftCardError.set(null);
    this.checkoutError.set(null);
    try {
      await this.shoppingCart.removeGiftCard();
      this.cart.reload();
    } catch (error) {
      this.removeGiftCardError.set(serverMessage(error, 'Could not remove the gift card.'));
    } finally {
      this.removingGiftCard.set(false);
      this.pending.set(false);
    }
  }

  protected giftCardNotAppliedLabel(reason: GiftCardNotAppliedReason): string {
    switch (reason) {
      case 'Expired':
        return 'This gift card has expired.';
      case 'Redeemed':
        return 'This gift card has already been used.';
      case 'NotRecipient':
        return 'This gift card belongs to another recipient.';
      case 'TotalIsZero':
        return 'The order total is already 0 EC.';
    }
  }

  protected ownsAllBundleTours(item: OrderItemDto): boolean {
    return item.tours.length > 0 && item.tours.every((tour) => tour.isOwned);
  }

  protected date(iso: string): string {
    return new Date(iso).toLocaleDateString('en-GB');
  }

  // Spending EC cannot be undone, so the page asks first. An order without any price is not asked about.
  protected askToPurchase(): void {
    if (this.checkoutBlocked() || !this.cart.hasValue()) {
      return;
    }
    if (this.cart.value().totalInEc === 0) {
      void this.checkout();
      return;
    }
    this.checkoutError.set(null);
    this.askedCart.set(this.cart.value());
    focusElement('confirm-purchase');
  }

  protected cancelPurchase(): void {
    this.askedCart.set(null);
    focusElement('buy');
  }

  protected async checkout(): Promise<void> {
    if (this.checkoutBlocked() || !this.cart.hasValue()) {
      return;
    }
    const contents = this.cart.value();
    const seenTotalInEc = contents.totalFromWalletInEc;
    const selectedTourId = this.tourId();
    this.pending.set(true);
    this.purchasing.set(true);
    this.cartNotice.set(null);
    this.checkoutError.set(null);
    try {
      await this.shoppingCart.checkout({ seenTotalInEc, confirmation: contents.confirmation });
      this.analytics.record('cart_purchased', {
        tour_count: contents.confirmation.items.reduce(
          (count, item) => count + item.tourIdsToAcquire.length,
          0,
        ),
        total_in_ec: seenTotalInEc,
        discount_in_ec:
          contents.totalInEc - contents.ownershipDiscountInEc - contents.discountedTotalInEc,
      });
      this.receipt.set({
        paidFromWallet: seenTotalInEc,
        hasBundles: contents.items.some((item) => item.bundleId !== null),
        tourId: contents.items.length === 1 ? contents.items[0].tourId : null,
      });
      this.focusCartTitle();
      this.clearTourSelection(selectedTourId);
    } catch (error) {
      const message = serverMessage(error, 'Could not complete the purchase.');
      switch (message) {
        case 'The cart total has changed. Review the cart and confirm the purchase again.':
          this.checkoutError.set('Your order total has changed. Please review and confirm again.');
          break;
        case 'The wallet changed while you were editing it. Refresh and try again.':
          this.checkoutError.set('Your purchase was not completed. Review your cart and confirm the purchase again.');
          break;
        default:
          this.checkoutError.set(message);
      }
    } finally {
      this.askedCart.set(null);
      this.cart.reload();
      this.wallet.reload();
      this.giftCards.reload();
      this.pending.set(false);
      this.purchasing.set(false);
    }
  }

  private clearTourSelection(tourId: string | undefined): void {
    if (tourId && !this.destroyRef.destroyed && this.tourId() === tourId) {
      void this.router.navigate(['/payment/cart'], { replaceUrl: true });
    }
  }

  private focusCartTitle(): void {
    if (!this.destroyRef.destroyed) {
      document.getElementById('payment-cart-title')?.focus();
    }
  }
}
