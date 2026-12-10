import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export const TRIALS_URL = '/api/payment/trials';

@Injectable({ providedIn: 'root' })
export class TourTrial {
  private readonly http = inject(HttpClient);

  async start(tourId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TRIALS_URL}/${tourId}`, null));
  }
}
