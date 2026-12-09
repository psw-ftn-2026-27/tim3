import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SetUserPositionDto } from '../../../shared/api/maps';

const BASE_URL = '/api/games/thematic-challenges/solving';

// The explorer's position belongs to the Maps module. The circle page is a page where the explorer
// sets it by clicking the map, so it saves it through the Maps endpoint (shared/map/README.md).
const POSITION_URL = '/api/maps/user-positions/me';

@Injectable({ providedIn: 'root' })
export class ThematicChallengeSolving {
  private readonly http = inject(HttpClient);

  async deactivate(thematicChallengeId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${thematicChallengeId}/deactivation`, null),
    );
  }

  // A challenge from the chain starts by the rules of its type, and that activation also makes it the active
  // challenge in the chain, so the circle calls the activation of that type.
  async activateQuiz(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/games/quizzes/${id}/activate`, {}));
  }

  async activateSocialChallenge(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/games/social-challenges/${id}/activate`, {}));
  }

  // The server answers with the id of the new participation, which the circle does not need.
  async activateLocationChallenge(id: string): Promise<void> {
    await firstValueFrom(
      this.http.post<string>(`/api/games/location-challenges/solving/${id}/activation`, null),
    );
  }

  async setPosition(position: SetUserPositionDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(POSITION_URL, position));
  }
}
