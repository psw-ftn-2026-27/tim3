import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AddRecommendedTourDto } from '../api/payment-api-types';
import { CART_URL } from '../shopping-cart/shopping-cart';

@Injectable({ providedIn: 'root' })
export class PartnerCollectionBrowsing {
  private readonly http = inject(HttpClient);

  async addRecommendedTour(dto: AddRecommendedTourDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${CART_URL}/items/recommended`, dto));
  }
}
