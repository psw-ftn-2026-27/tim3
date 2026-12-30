import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  AddPartnerRecommendationDto,
  MovePartnerRecommendationDto,
  SavePartnerCollectionDto,
} from '../api/payment-api-types';

export const PARTNER_COLLECTIONS_URL = '/api/payment/partner-collections';

@Injectable({ providedIn: 'root' })
export class PartnerCollectionAuthoring {
  private readonly http = inject(HttpClient);

  createDraft(details: SavePartnerCollectionDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(PARTNER_COLLECTIONS_URL, details));
  }

  async updateDetails(collectionId: string, details: SavePartnerCollectionDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${PARTNER_COLLECTIONS_URL}/${collectionId}`, details));
  }

  async add(collectionId: string, recommendation: AddPartnerRecommendationDto): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${PARTNER_COLLECTIONS_URL}/${collectionId}/recommendations`, recommendation),
    );
  }

  async remove(collectionId: string, productId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(`${PARTNER_COLLECTIONS_URL}/${collectionId}/recommendations/${productId}`),
    );
  }

  async move(collectionId: string, productId: string, move: MovePartnerRecommendationDto): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `${PARTNER_COLLECTIONS_URL}/${collectionId}/recommendations/${productId}/move`,
        move,
      ),
    );
  }

  async publish(collectionId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${PARTNER_COLLECTIONS_URL}/${collectionId}/publish`, {}));
  }

  async withdraw(collectionId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${PARTNER_COLLECTIONS_URL}/${collectionId}/withdraw`, {}));
  }
}
