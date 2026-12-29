import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { serverMessage } from '../../../../shared/util/server-message';
import { ChronicleEntryDto, ClubDetailsDto } from '../../api/social-api-types';
import { MemberAvatar } from '../../club-membership/member-avatar/member-avatar';
import { AdventMark } from '../advent-mark/advent-mark';
import { ClubChronicle } from '../club-chronicle';
import { PhotoGallery } from '../photo-gallery/photo-gallery';
import { PlacementMedal } from '../placement-medal/placement-medal';

const SHOWN_PEOPLE = 8;

// One story of the club news, with the commands of its author, the owner and its participants.
@Component({
  imports: [AdventMark, MemberAvatar, PhotoGallery, PlacementMedal, RouterLink],
  selector: 'app-entry-detail',
  styleUrl: './entry-detail.scss',
  templateUrl: './entry-detail.html',
})
export class EntryDetail {
  private readonly clubChronicle = inject(ClubChronicle);
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);

  readonly id = input.required<string>();
  readonly entryId = input.required<string>();

  protected readonly entry = httpResource<ChronicleEntryDto>(
    () => `/api/social/clubs/${this.id()}/chronicle/${this.entryId()}`,
  );

  // The club tells the page who the owner and the moderators are, so it can pick the buttons.
  protected readonly club = httpResource<ClubDetailsDto>(() => `/api/social/clubs/${this.id()}`);

  protected readonly entryErrorStatus = computed(() => {
    const failure = this.entry.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // "Saturday, December 8, 2026"
  protected readonly date = computed(() => {
    const entry = this.entry.value();
    if (!entry) {
      return '';
    }
    return new Date(entry.outingDate).toLocaleDateString('en-US', {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    });
  });

  protected readonly people = computed(() => {
    const count = this.entry.value()?.participants.length ?? 0;
    return count === 1 ? '1 person' : `${count} people`;
  });

  // The first eight people are shown; "+4 more" shows the others.
  protected readonly showAllPeople = signal(false);
  protected readonly shownPeople = computed(() => {
    const participants = this.entry.value()?.participants ?? [];
    return this.showAllPeople() ? participants : participants.slice(0, SHOWN_PEOPLE);
  });
  protected readonly hiddenPeople = computed(
    () => (this.entry.value()?.participants.length ?? 0) - this.shownPeople().length,
  );

  // Hiding the buttons is only display; the server decides who may edit, delete or remove themselves.
  private readonly isOwner = computed(
    () => this.club.hasValue() && this.club.value().ownerId === this.auth.user()?.id,
  );
  private readonly canModerate = computed(
    () => this.isOwner() || (this.club.hasValue() && this.club.value().role === 'Moderator'),
  );

  // The author edits their story while they are still the owner or a moderator.
  protected readonly canEdit = computed(
    () => this.entry.value()?.authorId === this.auth.user()?.id && this.canModerate(),
  );

  // The author deletes their story while they still have a role; the owner deletes a story whose
  // author is no longer the owner or a moderator.
  protected readonly canDelete = computed(() => {
    const authorId = this.entry.value()?.authorId;
    return this.canEdit() || (this.isOwner() && authorId !== undefined && !this.hasRole(authorId));
  });

  protected readonly isParticipant = computed(
    () =>
      this.entry
        .value()
        ?.participants.some((participant) => participant.userId === this.auth.user()?.id) ?? false,
  );

  protected readonly pending = signal(false);
  protected readonly commandError = signal<string | null>(null);
  // The page asks to confirm one command at a time: the delete or the removal of the user.
  protected readonly confirming = signal<'delete' | 'removeMe' | null>(null);

  protected async delete(): Promise<void> {
    this.commandError.set(null);
    this.confirming.set(null);
    this.pending.set(true);
    try {
      await this.clubChronicle.delete(this.id(), this.entryId());
      await this.router.navigate(['/social/clubs', this.id(), 'chronicle']);
    } catch (failure) {
      this.commandError.set(serverMessage(failure, 'Could not delete the story.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async removeMe(): Promise<void> {
    this.commandError.set(null);
    this.confirming.set(null);
    this.pending.set(true);
    try {
      await this.clubChronicle.removeMe(this.id(), this.entryId());
      this.entry.reload();
    } catch (failure) {
      this.commandError.set(serverMessage(failure, 'Could not remove you from the story.'));
    } finally {
      this.pending.set(false);
    }
  }

  private hasRole(userId: string): boolean {
    const club = this.club.value();
    return (
      club?.ownerId === userId ||
      club?.members.some((member) => member.userId === userId && member.role === 'Moderator') ===
        true
    );
  }
}
