import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SendFollowRequestDto } from '../api/social-api-types';

const FOLLOWING_URL = '/api/social/profile/following';
const REQUESTS_URL = '/api/social/follow-requests';

@Injectable({ providedIn: 'root' })
export class ProfileViewing {
  private readonly http = inject(HttpClient);

  async follow(dto: SendFollowRequestDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(REQUESTS_URL, dto));
  }

  async cancelRequest(requestId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${REQUESTS_URL}/${requestId}`));
  }

  async unfollow(followedId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${FOLLOWING_URL}/${followedId}`));
  }
}
