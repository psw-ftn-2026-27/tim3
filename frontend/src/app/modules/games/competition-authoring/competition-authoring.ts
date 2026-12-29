import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  CompetitionChallengeDto,
  CreateCompetitionDto,
  EditCompetitionDto,
} from '../api/games-api-types';

const BASE_URL = '/api/games/competitions';

// Removing a challenge from the chain deletes it through the delete endpoint of its own type.
const CHAIN_CHALLENGE_URLS = {
  Quiz: '/api/games/quizzes',
  SocialChallenge: '/api/games/social-challenges',
  LocationChallenge: '/api/games/location-challenges',
};

@Injectable({ providedIn: 'root' })
export class CompetitionAuthoring {
  private readonly http = inject(HttpClient);

  // The server answers with the new competition's id.
  async create(dto: CreateCompetitionDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  async edit(id: string, dto: EditCompetitionDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, dto));
  }

  async removeFromChain(challenge: CompetitionChallengeDto): Promise<void> {
    const url = CHAIN_CHALLENGE_URLS[challenge.type];
    await firstValueFrom(this.http.delete<void>(`${url}/${challenge.id}`));
  }

  async publish(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/publish`, {}));
  }

  async retire(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/retire`, {}));
  }

  async reactivate(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/reactivate`, {}));
  }

  async archive(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/archive`, {}));
  }

  async remove(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }
}
