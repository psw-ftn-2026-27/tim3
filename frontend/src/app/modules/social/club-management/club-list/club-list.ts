import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { ClubDto, ReceivedInvitationDto } from '../../api/social-api-types';
import { ClubCard } from '../club-card/club-card';
import { ClubManagement } from '../club-management';

@Component({
  imports: [ClubCard, RouterLink],
  selector: 'app-club-list',
  styleUrl: './club-list.scss',
  templateUrl: './club-list.html',
})
export class ClubList {
  private readonly clubManagement = inject(ClubManagement);
  protected readonly auth = inject(Auth);

  protected readonly clubs = httpResource<PageResult<ClubDto>>(
    () => '/api/social/clubs?page=1&pageSize=20',
  );

  protected readonly clubsErrorStatus = computed(() => {
    const failure = this.clubs.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  // Invitations wait for an answer, so they stand above the clubs. Only explorers get them.
  protected readonly invitations = httpResource<ReceivedInvitationDto[]>(() =>
    this.isExplorer() ? '/api/social/clubs/invitations' : undefined,
  );

  protected readonly pending = signal(false);
  protected readonly invitationError = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);

  protected async accept(invitation: ReceivedInvitationDto): Promise<void> {
    this.pending.set(true);
    this.invitationError.set(null);
    this.success.set(null);
    try {
      await this.clubManagement.acceptInvitation(invitation.clubId);
      this.success.set(`You joined ${invitation.clubName}.`);
      this.invitations.reload();
    } catch (failure) {
      this.invitationError.set(serverMessage(failure, 'Could not accept the invitation.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async decline(invitation: ReceivedInvitationDto): Promise<void> {
    this.pending.set(true);
    this.invitationError.set(null);
    this.success.set(null);
    try {
      await this.clubManagement.declineInvitation(invitation.clubId);
      this.invitations.reload();
    } catch (failure) {
      this.invitationError.set(serverMessage(failure, 'Could not decline the invitation.'));
    } finally {
      this.pending.set(false);
    }
  }
}
