import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ScheduleOutingDto } from '../api/social-api-types';

const BASE_URL = '/api/social/clubs';

@Injectable({ providedIn: 'root' })
export class OutingPlanning {
  private readonly http = inject(HttpClient);

  async schedule(clubId: string, dto: ScheduleOutingDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${BASE_URL}/${clubId}/outings`, dto));
  }
}
