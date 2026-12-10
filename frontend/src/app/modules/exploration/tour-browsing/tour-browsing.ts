import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { StartTourDto } from '../api/exploration-api-types';

@Injectable({ providedIn: 'root' })
export class TourBrowsing {
  private readonly http = inject(HttpClient);

  // The button lives on the purchased tour details and, for a tour on trial, on the tour page, so
  // the command is this group's, although the server serves it from the TourExecuting group. It
  // answers with the new execution's id.
  async startTour(dto: StartTourDto): Promise<string> {
    return firstValueFrom(this.http.post<string>('/api/exploration/tour-executions', dto));
  }
}
