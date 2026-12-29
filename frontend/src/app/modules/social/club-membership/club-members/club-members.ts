import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { ClubDetailsDto, ClubMemberDto, ClubUserDto, MemberRole } from '../../api/social-api-types';
import { ClubHeader } from '../club-header/club-header';
import { ClubTabs } from '../club-tabs/club-tabs';
import { MemberAvatar } from '../member-avatar/member-avatar';
import { MemberCard, MemberCommands } from '../member-card/member-card';
import { ClubMembership } from '../club-membership';

const PAGE_SIZE = 20;

// The owner first, then the moderators, then the other members.
const ROLE_ORDER: Record<MemberRole, number> = { Owner: 0, Moderator: 1, Member: 2 };

@Component({
  imports: [ClubHeader, ClubTabs, FormField, MemberAvatar, MemberCard, RouterLink],
  selector: 'app-club-members',
  styleUrl: './club-members.scss',
  templateUrl: './club-members.html',
})
export class ClubMembers {
  private readonly clubMembership = inject(ClubMembership);
  private readonly auth = inject(Auth);

  readonly id = input.required<string>();

  protected readonly club = httpResource<ClubDetailsDto>(() => `/api/social/clubs/${this.id()}`);

  protected readonly clubErrorStatus = computed(() => {
    const failure = this.club.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // Hiding the buttons is only display; the server decides who may change the membership.
  protected readonly isOwner = computed(
    () => this.club.hasValue() && this.club.value().ownerId === this.auth.user()?.id,
  );
  // The owner and the moderators resolve join requests and remove regular members.
  protected readonly canModerate = computed(
    () => this.isOwner() || (this.club.hasValue() && this.club.value().role === 'Moderator'),
  );

  protected readonly crew = computed(() =>
    [...(this.club.hasValue() ? this.club.value().members : [])].sort(
      (first, second) => ROLE_ORDER[first.role] - ROLE_ORDER[second.role],
    ),
  );

  // The same rules as before, now gathered for the menu of each card: the owner promotes a regular
  // member, hands over the ownership and removes anyone but themselves; a moderator removes a regular member.
  protected commandsFor(member: ClubMemberDto): MemberCommands {
    const byOwner = this.isOwner() && member.role !== 'Owner';
    return {
      promote: byOwner && member.role === 'Member',
      transfer: byOwner,
      remove: byOwner || (this.canModerate() && member.role === 'Member'),
    };
  }

  // The invitations still waiting; a failed load shows its own error and lists none.
  protected readonly waitingInvitations = computed(() =>
    this.invitations.hasValue() ? this.invitations.value() : [],
  );

  // The requests and the invitations waiting for an answer; the section is left out without any.
  protected readonly waitingCount = computed(() => {
    const requests =
      this.canModerate() && this.club.hasValue() ? this.club.value().pendingRequests.length : 0;
    return requests + this.waitingInvitations().length;
  });

  // "Invite someone" opens the search of explorers under the crew.
  protected readonly inviting = signal(false);

  protected openInvite(): void {
    this.inviting.set(true);
    focusElement('invitee-text');
  }

  // Only the owner sees the pending invitations, so nobody else sends this request.
  protected readonly invitations = httpResource<ClubUserDto[]>(() =>
    this.isOwner() ? `/api/social/clubs/${this.id()}/invitations` : undefined,
  );

  protected readonly form = form(signal({ text: '' }), (path) => {
    required(path.text, { message: 'Enter a username.' });
  });

  protected readonly searchedText = signal<string | null>(null);
  protected readonly page = signal(1);

  protected readonly invitees = httpResource<PageResult<ClubUserDto>>(() => {
    const text = this.searchedText();
    if (text === null) {
      return undefined;
    }
    return `/api/social/clubs/invitees?text=${encodeURIComponent(text)}&page=${this.page()}&pageSize=${PAGE_SIZE}`;
  });

  protected readonly pending = signal(false);
  // Each message is shown next to the part of the page whose command failed.
  protected readonly resolveError = signal<string | null>(null);
  protected readonly memberError = signal<string | null>(null);
  protected readonly invitationError = signal<string | null>(null);
  protected readonly inviteError = signal<{ userId: string; message: string } | null>(null);
  // The member whose row asks the owner to confirm the transfer of ownership.
  protected readonly confirmingOwnerId = signal<string | null>(null);

  protected async accept(requesterId: string): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.acceptRequest(this.id(), requesterId);
      this.club.reload();
    } catch (failure) {
      this.resolveError.set(serverMessage(failure, 'Could not accept the join request.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async reject(requesterId: string): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.rejectRequest(this.id(), requesterId);
      this.club.reload();
    } catch (failure) {
      this.resolveError.set(serverMessage(failure, 'Could not reject the join request.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async removeMember(memberId: string): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.removeMember(this.id(), memberId);
      this.reload();
    } catch (failure) {
      this.memberError.set(serverMessage(failure, 'Could not remove the member.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async promoteToModerator(memberId: string): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.promoteToModerator(this.id(), memberId);
      this.club.reload();
    } catch (failure) {
      this.memberError.set(serverMessage(failure, 'Could not make the member a moderator.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async transferOwnership(newOwnerId: string): Promise<void> {
    this.clearErrors();
    this.confirmingOwnerId.set(null);
    this.pending.set(true);
    try {
      await this.clubMembership.transferOwnership(this.id(), newOwnerId);
      this.club.reload();
    } catch (failure) {
      this.memberError.set(serverMessage(failure, 'Could not transfer the ownership.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected search(event: Event): void {
    event.preventDefault();
    this.clearErrors();
    const text = this.form.text().value().trim();
    if (text === '') {
      return;
    }
    this.page.set(1);
    this.searchedText.set(text);
  }

  protected hasNextPage(): boolean {
    const total = this.invitees.hasValue() ? this.invitees.value().totalCount : 0;
    return this.page() * PAGE_SIZE < total;
  }

  protected previousPage(): void {
    this.clearErrors();
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.clearErrors();
    this.page.update((page) => page + 1);
  }

  protected async invite(user: ClubUserDto): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.invite(this.id(), user.userId);
      this.reload();
    } catch (failure) {
      this.inviteError.set({
        userId: user.userId,
        message: `${user.displayName}: ${serverMessage(failure, 'Could not send the invitation.')}`,
      });
    } finally {
      this.pending.set(false);
    }
  }

  protected async withdrawInvitation(inviteeId: string): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.withdrawInvitation(this.id(), inviteeId);
      this.reload();
    } catch (failure) {
      this.invitationError.set(serverMessage(failure, 'Could not withdraw the invitation.'));
    } finally {
      this.pending.set(false);
    }
  }

  private reload(): void {
    this.club.reload();
    this.invitations.reload();
  }

  private clearErrors(): void {
    this.resolveError.set(null);
    this.memberError.set(null);
    this.invitationError.set(null);
    this.inviteError.set(null);
  }
}
