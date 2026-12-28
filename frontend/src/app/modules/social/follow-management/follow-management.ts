import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SendFollowRequestDto } from '../api/social-api-types';

const PROFILE_URL = '/api/social/profile';
const REQUESTS_URL = '/api/social/follow-requests';
const SUGGESTIONS_URL = '/api/social/follow-suggestions';

@Injectable({ providedIn: 'root' })
export class FollowManagement {
  private readonly http = inject(HttpClient);

  async removeFollower(followerId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${PROFILE_URL}/followers/${followerId}`));
  }

  async unfollow(followedId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${PROFILE_URL}/following/${followedId}`));
  }

  async follow(dto: SendFollowRequestDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(REQUESTS_URL, dto));
  }

  async cancel(requestId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${REQUESTS_URL}/${requestId}`));
  }

  async accept(requestId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${REQUESTS_URL}/${requestId}/accept`, {}));
  }

  async reject(requestId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${REQUESTS_URL}/${requestId}/reject`, {}));
  }

  async dismissSuggestion(userId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${SUGGESTIONS_URL}/${userId}/dismiss`, {}));
  }
}
