import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { EditChronicleEntryDto, RecordChronicleEntryDto } from '../api/social-api-types';

const BASE_URL = '/api/social/clubs';

@Injectable({ providedIn: 'root' })
export class ClubChronicle {
  private readonly http = inject(HttpClient);

  async record(clubId: string, dto: RecordChronicleEntryDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${BASE_URL}/${clubId}/chronicle`, dto));
  }

  async edit(clubId: string, entryId: string, dto: EditChronicleEntryDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${clubId}/chronicle/${entryId}`, dto));
  }

  async delete(clubId: string, entryId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${clubId}/chronicle/${entryId}`));
  }

  // The server takes the user from the token, so a participant removes only themselves.
  async removeMe(clubId: string, entryId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(`${BASE_URL}/${clubId}/chronicle/${entryId}/participants`),
    );
  }
}
