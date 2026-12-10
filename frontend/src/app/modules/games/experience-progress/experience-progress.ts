import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CreateGoalDto } from '../api/games-api-types';

const PERSONAL_GOALS_URL = '/api/games/personal-goals';

@Injectable({ providedIn: 'root' })
export class ExperienceProgress {
  private readonly http = inject(HttpClient);

  // The server answers with the new goal's id.
  async createGoal(dto: CreateGoalDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(PERSONAL_GOALS_URL, dto));
  }
}
