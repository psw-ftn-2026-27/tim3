import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SelectClubDto } from '../api/games-api-types';

@Injectable({ providedIn: 'root' })
export class ClubSelecting {
  private readonly http = inject(HttpClient);

  // Makes the explorer's first selection or changes the existing one.
  async selectClub(dto: SelectClubDto): Promise<void> {
    await firstValueFrom(this.http.put<void>('/api/games/club-selection', dto));
  }
}
