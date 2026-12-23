import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SetUserPositionDto } from '../../../shared/api/maps';
import { ReviewInputDto, StartTourDto } from '../api/exploration-api-types';

@Injectable({ providedIn: 'root' })
export class TourBrowsing {
  private readonly http = inject(HttpClient);

  // The button lives on the purchased tour details and, for a tour on trial, on the tour page, so
  // the command is this group's, although the server serves it from the TourExecuting group. It
  // answers with the new execution's id.
  async startTour(dto: StartTourDto): Promise<string> {
    return firstValueFrom(this.http.post<string>('/api/exploration/tour-executions', dto));
  }

  // The platform Maps module stores the position; a tour cannot start without one.
  async setPosition(position: SetUserPositionDto): Promise<void> {
    await firstValueFrom(this.http.put<void>('/api/maps/user-positions/me', position));
  }

  // The review form lives on the purchased tour details, so both review commands are this
  // group's, although the server serves them from the TourReviewing group.
  async writeReview(tourId: string, dto: ReviewInputDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/exploration/tours/${tourId}/reviews`, dto));
  }

  // The server finds the review by the tour and the logged-in tourist, so no review id is sent.
  async editReview(tourId: string, dto: ReviewInputDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`/api/exploration/tours/${tourId}/reviews/mine`, dto));
  }
}
