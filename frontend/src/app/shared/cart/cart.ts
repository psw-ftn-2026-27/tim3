import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, computed, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Auth } from '../../core/auth/auth';

// Payment: GET /api/payment/cart. Only the fields used outside the Payment module.
interface CartData {
  items: { tourId: string | null }[];
}

// The explorer's cart outside the Payment module: the header shows how many items it holds, and
// the "Add to cart" button adds a tour from any page. They share this one copy, so the number in
// the header changes as soon as a tour is added.
@Injectable({ providedIn: 'root' })
export class Cart {
  private readonly auth = inject(Auth);
  private readonly http = inject(HttpClient);

  // Only an explorer has a cart.
  private readonly contents = httpResource<CartData>(() =>
    this.auth.user()?.roles.includes('explorer') ? '/api/payment/cart' : undefined,
  );

  // null while the cart is not loaded.
  readonly count = computed(() =>
    this.contents.hasValue() ? this.contents.value().items.length : null,
  );

  has(tourId: string): boolean {
    return (
      this.contents.hasValue() && this.contents.value().items.some((item) => item.tourId === tourId)
    );
  }

  async add(tourId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/payment/cart/items/${tourId}`, {}));
    this.contents.reload();
  }

  reload(): void {
    this.contents.reload();
  }
}
