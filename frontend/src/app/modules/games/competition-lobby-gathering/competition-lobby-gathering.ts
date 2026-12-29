import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SetUserPositionDto } from '../../../shared/api/maps';
import { TeamNameDto } from '../api/games-api-types';

const COMPETITIONS_URL = '/api/games/competitions';
const LOBBIES_URL = '/api/games/lobbies';

@Injectable({ providedIn: 'root' })
export class CompetitionLobbyGathering {
  private readonly http = inject(HttpClient);

  // The explorer sets their position on the lobby page map; the platform Maps module stores it.
  async setPosition(position: SetUserPositionDto): Promise<void> {
    await firstValueFrom(this.http.put<void>('/api/maps/user-positions/me', position));
  }

  // The server answers with the new lobby's id.
  async open(competitionId: string): Promise<string> {
    return firstValueFrom(
      this.http.post<string>(`${COMPETITIONS_URL}/${competitionId}/lobbies`, {}),
    );
  }

  // The server reads the explorer's saved position itself, so joining carries no body.
  async join(lobbyId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${LOBBIES_URL}/${lobbyId}/join`, {}));
  }

  async leave(lobbyId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${LOBBIES_URL}/${lobbyId}/leave`, {}));
  }

  async start(lobbyId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${LOBBIES_URL}/${lobbyId}/start`, {}));
  }

  async close(lobbyId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${LOBBIES_URL}/${lobbyId}/close`, {}));
  }

  // The server answers with the new team's id.
  async createTeam(lobbyId: string, dto: TeamNameDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${LOBBIES_URL}/${lobbyId}/teams`, dto));
  }

  async joinTeam(lobbyId: string, teamId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${LOBBIES_URL}/${lobbyId}/teams/${teamId}/join`, {}),
    );
  }

  async leaveTeam(lobbyId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${LOBBIES_URL}/${lobbyId}/teams/leave`, {}));
  }

  async renameTeam(lobbyId: string, teamId: string, dto: TeamNameDto): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(`${LOBBIES_URL}/${lobbyId}/teams/${teamId}/name`, dto),
    );
  }
}
