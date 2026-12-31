import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SetUserPositionDto } from '../../../shared/api/maps';
import { SubmitAnswerDto } from '../api/games-api-types';

const QUIZZES_URL = '/api/games/quizzes';
const LOCATION_CHALLENGES_URL = '/api/games/location-challenges/solving';
const SOCIAL_CHALLENGES_URL = '/api/games/social-challenges';

// A challenge in a race is solved through the commands of its type, with the lobby of the race.
@Injectable({ providedIn: 'root' })
export class CompetitionRacing {
  private readonly http = inject(HttpClient);

  // The explorer sets their position on the race page map; the platform Maps module stores it.
  async setPosition(position: SetUserPositionDto): Promise<void> {
    await firstValueFrom(this.http.put<void>('/api/maps/user-positions/me', position));
  }

  async abandon(lobbyId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/games/lobbies/${lobbyId}/race/abandon`, {}));
  }

  async activateQuiz(id: string, lobbyId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${QUIZZES_URL}/${id}/activate?lobbyId=${lobbyId}`, {}),
    );
  }

  async submitAnswer(id: string, lobbyId: string, dto: SubmitAnswerDto): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${QUIZZES_URL}/${id}/answers?lobbyId=${lobbyId}`, dto),
    );
  }

  // The server answers with the id of the new participation, which the race does not need.
  async activateLocationChallenge(id: string, lobbyId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<string>(
        `${LOCATION_CHALLENGES_URL}/${id}/activation?lobbyId=${lobbyId}`,
        null,
      ),
    );
  }

  async checkLocation(id: string, lobbyId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `${LOCATION_CHALLENGES_URL}/${id}/location-check?lobbyId=${lobbyId}`,
        null,
      ),
    );
  }

  async activateSocialChallenge(id: string, lobbyId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${SOCIAL_CHALLENGES_URL}/${id}/activate?lobbyId=${lobbyId}`, {}),
    );
  }

  // The server reads the explorer's saved position itself, so the report carries no body.
  async reportPosition(id: string, lobbyId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `${SOCIAL_CHALLENGES_URL}/${id}/position-reports?lobbyId=${lobbyId}`,
        {},
      ),
    );
  }
}
