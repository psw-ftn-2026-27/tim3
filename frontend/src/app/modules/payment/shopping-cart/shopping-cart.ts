import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CheckoutDto, EnterCouponDto } from '../api/payment-api-types';

export const CART_URL = '/api/payment/cart';

@Injectable({ providedIn: 'root' })
export class ShoppingCart {
  private readonly http = inject(HttpClient);

  async add(tourId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${CART_URL}/items/${tourId}`, {}));
  }

  async removeProduct(productId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${CART_URL}/items/products/${productId}`));
  }

  async enterCoupon(dto: EnterCouponDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${CART_URL}/coupons`, dto));
  }

  async removeCoupon(couponId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${CART_URL}/coupons/${couponId}`));
  }

  async enterGiftCard(giftCardId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${CART_URL}/gift-card/${giftCardId}`, {}));
  }

  async removeGiftCard(): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${CART_URL}/gift-card`));
  }

  async checkout(dto: CheckoutDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${CART_URL}/checkout`, dto));
  }
}
