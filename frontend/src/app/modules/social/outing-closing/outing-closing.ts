import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { RecordAttendanceDto } from '../api/social-api-types';

const BASE_URL = '/api/social/clubs';

@Injectable({ providedIn: 'root' })
export class OutingClosing {
  private readonly http = inject(HttpClient);

  // Saves who was at the outing as a new entry in the club's chronicle and returns its ID.
  async recordAttendance(
    clubId: string,
    outingId: string,
    dto: RecordAttendanceDto,
  ): Promise<string> {
    return firstValueFrom(
      this.http.post<string>(`${BASE_URL}/${clubId}/outings/${outingId}/attendance`, dto),
    );
  }
}
