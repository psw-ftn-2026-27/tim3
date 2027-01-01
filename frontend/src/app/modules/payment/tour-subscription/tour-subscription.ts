import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { NextTierDto, SubscribeDto } from '../api/payment-api-types';

export const SUBSCRIPTION_URL = '/api/payment/subscription';

@Injectable({ providedIn: 'root' })
export class TourSubscription {
  private readonly http = inject(HttpClient);

  async subscribe(dto: SubscribeDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(SUBSCRIPTION_URL, dto));
  }

  async cancel(): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${SUBSCRIPTION_URL}/cancel`, null));
  }

  async resume(): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${SUBSCRIPTION_URL}/resume`, null));
  }

  async chooseNextTier(dto: NextTierDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${SUBSCRIPTION_URL}/next-tier`, dto));
  }
}
