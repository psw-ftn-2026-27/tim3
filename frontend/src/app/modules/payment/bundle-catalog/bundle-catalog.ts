import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CART_URL } from '../shopping-cart/shopping-cart';

@Injectable({ providedIn: 'root' })
export class BundleCatalog {
  private readonly http = inject(HttpClient);

  async addToCart(productId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${CART_URL}/items/products/${productId}`, {}));
  }
}
