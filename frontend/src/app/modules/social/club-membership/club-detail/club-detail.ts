import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { form } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ActivityRating,
  AwaitingOutingDto,
  ChronicleEntryDto,
  ClubActivityDto,
  ClubCalendarDto,
  ClubDetailsDto,
  ReceivedInvitationDto,
  ScheduledOutingDto,
} from '../../api/social-api-types';
import { ClubHeader } from '../club-header/club-header';
import { ClubMembership } from '../club-membership';
import { ClubOuting } from '../club-outing/club-outing';
import { StoryTeaser } from '../../club-chronicle/story-teaser/story-teaser';
import { ClubTabs } from '../club-tabs/club-tabs';

const RATING_LABELS: Record<ActivityRating, string> = {
  Active: 'Active',
  ModeratelyActive: 'Moderately active',
  Inactive: 'Inactive',
};

@Component({
  imports: [ClubHeader, ClubOuting, ClubTabs, RouterLink, StoryTeaser],
  selector: 'app-club-detail',
  styleUrl: './club-detail.scss',
  templateUrl: './club-detail.html',
})
export class ClubDetail {
  private readonly clubMembership = inject(ClubMembership);
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly club = httpResource<ClubDetailsDto>(() => `/api/social/clubs/${this.id()}`);

  protected readonly clubErrorStatus = computed(() => {
    const failure = this.club.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The activity loads on its own, so when it fails only the Activity card shows the error.
  protected readonly activity = httpResource<ClubActivityDto>(
    () => `/api/social/clubs/${this.id()}/activity`,
  );

  // The three newest stories of the club news; the section is left out while the club has none.
  protected readonly latestStories = httpResource<PageResult<ChronicleEntryDto>>(
    () => `/api/social/clubs/${this.id()}/chronicle?page=1&pageSize=3`,
  );

  // The announcement loads on its own, so when it fails only the advent calendar card shows the error.
  protected readonly outing = httpResource<ScheduledOutingDto>(
    () => `/api/social/clubs/${this.id()}/outings/scheduled`,
  );

  // The calendar of gifts loads on its own as well; it is empty for a non-member and without an outing.
  protected readonly calendar = httpResource<ClubCalendarDto>(
    () => `/api/social/clubs/${this.id()}/outings/calendar`,
  );
  protected readonly outingCalendar = computed(() =>
    this.calendar.hasValue() ? this.calendar.value().calendar : null,
  );
  // "Open it" on the invitation opens the same parcel as a click on today's gift.
  protected readonly todayParcel = computed(
    () => this.outingCalendar()?.parcels.find((parcel) => parcel.state === 'Today') ?? null,
  );

  // The parcel whose puzzle is shown under the calendar, and the answer typed for it.
  protected readonly openDay = signal<string | null>(null);
  protected readonly answerForm = form(signal({ answer: '' }));
  protected readonly answerCorrect = signal<boolean | null>(null);

  // Hiding the buttons is only display; the server decides who may send or resolve a request.
  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );
  protected readonly isOwner = computed(
    () => this.club.hasValue() && this.club.value().ownerId === this.auth.user()?.id,
  );
  // The owner and the moderators answer join requests, so the Members tab tells them how many wait.
  protected readonly canModerate = computed(
    () => this.isOwner() || (this.club.hasValue() && this.club.value().role === 'Moderator'),
  );

  // Members see the advent calendar card only while an outing is scheduled; the owner and the
  // moderators always see it, because it is where they plan one.
  protected readonly showOutingCard = computed(
    () =>
      this.canModerate() ||
      this.outing.error() !== undefined ||
      (this.outing.hasValue() && this.outing.value().announcement !== null),
  );

  // Past outings whose attendance is not saved yet. Only the owner and the moderators wrap them
  // up, so only they ask; the list stands above the rest of the page until each one is saved.
  protected readonly awaitingOutings = httpResource<AwaitingOutingDto[]>(() =>
    this.canModerate() ? `/api/social/clubs/${this.id()}/outings/awaiting-wrap-up` : undefined,
  );

  // The server refuses a join request from an invited explorer, so the page offers the invitation.
  protected readonly receivedInvitations = httpResource<ReceivedInvitationDto[]>(() =>
    this.isExplorer() ? '/api/social/clubs/invitations' : undefined,
  );
  protected readonly isInvited = computed(
    () =>
      this.receivedInvitations.hasValue() &&
      this.receivedInvitations.value().some((invitation) => invitation.clubId === this.id()),
  );

  protected readonly pending = signal(false);
  // Each message is shown next to the part of the page whose command failed.
  protected readonly requestError = signal<string | null>(null);
  protected readonly withdrawError = signal<string | null>(null);
  protected readonly deleteError = signal<string | null>(null);
  protected readonly confirmingDelete = signal(false);
  protected readonly cancelOutingError = signal<string | null>(null);
  protected readonly invitationError = signal<string | null>(null);
  protected readonly openParcelError = signal<string | null>(null);
  protected readonly answerError = signal<string | null>(null);

  protected ratingLabel(rating: ActivityRating): string {
    return RATING_LABELS[rating];
  }

  // "3.5"
  protected average(participants: number): string {
    return (Math.round(participants * 10) / 10).toString();
  }

  // "Sun 27 Dec"
  protected departure(departureDate: string): string {
    return new Date(departureDate).toLocaleDateString('en-GB', {
      weekday: 'short',
      day: 'numeric',
      month: 'short',
      timeZone: 'UTC',
    });
  }

  // "Oct 2026"
  protected month(busiestMonth: string): string {
    return new Date(busiestMonth).toLocaleDateString('en-US', {
      month: 'short',
      year: 'numeric',
      timeZone: 'UTC',
    });
  }

  protected async requestToJoin(): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.requestToJoin(this.id());
      this.club.reload();
    } catch (failure) {
      this.requestError.set(serverMessage(failure, 'Could not send the join request.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async acceptInvitation(): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.acceptInvitation(this.id());
      this.club.reload();
      this.receivedInvitations.reload();
      // A new member changes the share of members who take part, and so the rating.
      this.activity.reload();
    } catch (failure) {
      this.requestError.set(serverMessage(failure, 'Could not accept the invitation.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async declineInvitation(): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.declineInvitation(this.id());
      this.receivedInvitations.reload();
    } catch (failure) {
      this.requestError.set(serverMessage(failure, 'Could not decline the invitation.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async withdrawRequest(): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.withdrawRequest(this.id());
      this.club.reload();
    } catch (failure) {
      this.withdrawError.set(serverMessage(failure, 'Could not withdraw the join request.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected askToDelete(): void {
    this.clearErrors();
    this.confirmingDelete.set(true);
    focusElement('delete-club');
  }

  protected async deleteClub(): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.deleteClub(this.id());
      await this.router.navigate(['/social/clubs']);
    } catch (failure) {
      this.deleteError.set(serverMessage(failure, 'Could not delete the club.'));
    } finally {
      this.pending.set(false);
      this.confirmingDelete.set(false);
    }
  }

  protected async cancelOuting(outingId: string): Promise<void> {
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.cancelOuting(this.id(), outingId);
      this.outing.reload();
    } catch (failure) {
      this.cancelOutingError.set(serverMessage(failure, 'Could not cancel the outing.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async openParcel(day: string): Promise<void> {
    const outingCalendar = this.outingCalendar();
    if (outingCalendar === null) {
      return;
    }
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.openParcel(this.id(), outingCalendar.outingId, day);
      this.openDay.set(day);
      this.answerCorrect.set(null);
      this.answerForm.answer().value.set('');
      this.calendar.reload();
      focusElement('parcel-puzzle');
    } catch (failure) {
      this.openParcelError.set(serverMessage(failure, 'Could not open the gift.'));
    } finally {
      this.pending.set(false);
    }
  }

  // A wrong answer is not a failure: the server records the attempt and the user tries again.
  protected async submitAnswer(event: Event): Promise<void> {
    event.preventDefault();
    const outingCalendar = this.outingCalendar();
    const day = this.openDay();
    const answer = this.answerForm.answer().value();
    if (outingCalendar === null || day === null || answer.trim() === '') {
      return;
    }
    this.clearErrors();
    this.answerCorrect.set(null);
    this.pending.set(true);
    try {
      const outcome = await this.clubMembership.submitAnswer(
        this.id(),
        outingCalendar.outingId,
        day,
        { answer },
      );
      this.answerCorrect.set(outcome.isCorrect);
      this.calendar.reload();
    } catch (failure) {
      this.answerError.set(serverMessage(failure, 'Could not check the answer.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async dismissInvitation(): Promise<void> {
    const outingCalendar = this.outingCalendar();
    if (outingCalendar === null) {
      return;
    }
    this.clearErrors();
    this.pending.set(true);
    try {
      await this.clubMembership.dismissInvitation(this.id(), outingCalendar.outingId);
      this.calendar.reload();
    } catch (failure) {
      this.invitationError.set(serverMessage(failure, 'Could not close the invitation.'));
    } finally {
      this.pending.set(false);
    }
  }

  private clearErrors(): void {
    this.requestError.set(null);
    this.withdrawError.set(null);
    this.deleteError.set(null);
    this.cancelOutingError.set(null);
    this.invitationError.set(null);
    this.openParcelError.set(null);
    this.answerError.set(null);
  }
}
