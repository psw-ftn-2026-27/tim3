import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SetUserPositionDto } from '../../../shared/api/maps';

const BASE_URL = '/api/exploration/tour-executions';
const SUGGESTIONS_URL = '/api/exploration/tour-suggestions';

// The explorer's position belongs to the Maps module. The active tour page is a page where
// the explorer sets it by clicking the map, so it saves it through the Maps endpoint
// (shared/map/README.md, "Setting the position").
const POSITION_URL = '/api/maps/user-positions/me';

@Injectable({ providedIn: 'root' })
export class TourExecuting {
  private readonly http = inject(HttpClient);

  async abandon(): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/active/abandon`, null));
  }

  // The server reads the saved position itself and records the next key point when it is near.
  async check(): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/active/check`, null));
  }

  async dismissSuggestion(tourId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${SUGGESTIONS_URL}/${tourId}/dismiss`, null));
  }

  async setPosition(position: SetUserPositionDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(POSITION_URL, position));
  }
}
