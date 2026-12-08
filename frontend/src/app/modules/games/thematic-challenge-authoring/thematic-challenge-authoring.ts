import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  ChainChallengeDto,
  CreateThematicChallengeDto,
  UpdateThematicChallengeDto,
} from '../api/games-api-types';

const BASE_URL = '/api/games/thematic-challenges';

// Removing a challenge from the chain deletes it through the delete endpoint of its own type.
const CHAIN_CHALLENGE_URLS = {
  Quiz: '/api/games/quizzes',
  SocialChallenge: '/api/games/social-challenges',
  LocationChallenge: '/api/games/location-challenges',
};

@Injectable({ providedIn: 'root' })
export class ThematicChallengeAuthoring {
  private readonly http = inject(HttpClient);

  // The server answers with the new thematic challenge's id.
  async create(dto: CreateThematicChallengeDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  async update(id: string, dto: UpdateThematicChallengeDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, dto));
  }

  // Deletes the thematic challenge together with every challenge in its chain.
  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }

  // Publishes the thematic challenge together with every challenge in its chain.
  async publish(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/publish`, null));
  }

  async removeFromChain(challenge: ChainChallengeDto): Promise<void> {
    const url = CHAIN_CHALLENGE_URLS[challenge.type];
    await firstValueFrom(this.http.delete<void>(`${url}/${challenge.id}`));
  }
}
