import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AnswerOutcomeDto, SubmitAnswerDto } from '../api/social-api-types';

const BASE_URL = '/api/social/clubs';

@Injectable({ providedIn: 'root' })
export class ClubMembership {
  private readonly http = inject(HttpClient);

  async requestToJoin(clubId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${clubId}/join-requests`, null));
  }

  async withdrawRequest(clubId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${clubId}/join-requests`));
  }

  async acceptRequest(clubId: string, requesterId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${clubId}/join-requests/${requesterId}/accept`, null),
    );
  }

  async rejectRequest(clubId: string, requesterId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${clubId}/join-requests/${requesterId}/reject`, null),
    );
  }

  // Answered here as well as on the club list, so an invited explorer can join from the club.
  async acceptInvitation(clubId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${clubId}/invitations/accept`, null));
  }

  async declineInvitation(clubId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${clubId}/invitations/decline`, null));
  }

  async invite(clubId: string, inviteeId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${clubId}/invitations/${inviteeId}`, null),
    );
  }

  async withdrawInvitation(clubId: string, inviteeId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${clubId}/invitations/${inviteeId}`));
  }

  async removeMember(clubId: string, memberId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${clubId}/members/${memberId}`));
  }

  async promoteToModerator(clubId: string, memberId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${clubId}/members/${memberId}/promote`, null),
    );
  }

  async transferOwnership(clubId: string, newOwnerId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${clubId}/members/${newOwnerId}/transfer-ownership`, null),
    );
  }

  async deleteClub(clubId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${clubId}`));
  }

  // The outing is cancelled from its announcement on the club page.
  async cancelOuting(clubId: string, outingId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${clubId}/outings/${outingId}/cancel`, null),
    );
  }

  // The parcel calendar of the scheduled outing; day is "2026-12-28".
  async openParcel(clubId: string, outingId: string, day: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${clubId}/outings/${outingId}/parcels/${day}/open`, null),
    );
  }

  async submitAnswer(
    clubId: string,
    outingId: string,
    day: string,
    dto: SubmitAnswerDto,
  ): Promise<AnswerOutcomeDto> {
    return firstValueFrom(
      this.http.post<AnswerOutcomeDto>(
        `${BASE_URL}/${clubId}/outings/${outingId}/parcels/${day}/answers`,
        dto,
      ),
    );
  }

  async dismissInvitation(clubId: string, outingId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${clubId}/outings/${outingId}/invitation/dismiss`, null),
    );
  }
}
