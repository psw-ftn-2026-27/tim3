import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { UpdateIdentityDto } from '../api/social-api-types';

const BASE_URL = '/api/social/profile/identity';
const RECOMMENDATION_SETTINGS_URL = '/api/social/recommendation-settings';

@Injectable({ providedIn: 'root' })
export class ProfileEditing {
  private readonly http = inject(HttpClient);

  async updateIdentity(dto: UpdateIdentityDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(BASE_URL, dto));
  }

  async optOutOfRecommendations(): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${RECOMMENDATION_SETTINGS_URL}/opt-out`, {}));
  }

  async optInToRecommendations(): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${RECOMMENDATION_SETTINGS_URL}/opt-in`, {}));
  }
}
