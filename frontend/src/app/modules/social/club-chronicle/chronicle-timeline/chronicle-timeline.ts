import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ChronicleEntryDto,
  ChronicleFilterDto,
  ClubDetailsDto,
  EntryKind,
} from '../../api/social-api-types';
import { ClubHeader } from '../../club-membership/club-header/club-header';
import { ClubTabs } from '../../club-membership/club-tabs/club-tabs';
import { ClubChronicle } from '../club-chronicle';

const PAGE_SIZE = 20;

@Component({
  imports: [ClubHeader, ClubTabs, RouterLink],
  selector: 'app-chronicle-timeline',
  styleUrl: './chronicle-timeline.scss',
  templateUrl: './chronicle-timeline.html',
})
export class ChronicleTimeline {
  private readonly clubChronicle = inject(ClubChronicle);
  private readonly auth = inject(Auth);

  readonly id = input.required<string>();

  // The club tells the page who the owner and the moderators are, so it can pick the buttons.
  protected readonly club = httpResource<ClubDetailsDto>(() => `/api/social/clubs/${this.id()}`);

  // The chronicle grows without limit, so it is read one page at a time; a page may split a
  // month, and the timeline groups only the entries it has loaded.
  protected readonly page = signal(1);

  // The server filters before it splits the chronicle into pages, so every page holds only the
  // picked kind. The filter is page state: it starts at all entries on every visit.
  protected readonly filter = signal<ChronicleFilterDto>({ kind: null });

  protected readonly chronicle = httpResource<PageResult<ChronicleEntryDto>>(() => {
    const kind = this.filter().kind;
    const kindQuery = kind === null ? '' : `&kind=${kind}`;
    return `/api/social/clubs/${this.id()}/chronicle?page=${this.page()}&pageSize=${PAGE_SIZE}${kindQuery}`;
  });

  protected readonly clubErrorStatus = computed(() => {
    const failure = this.club.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly chronicleErrorStatus = computed(() => {
    const failure = this.chronicle.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // Hiding the buttons is only display; the server decides who may add, edit or delete an entry.
  protected readonly isOwner = computed(
    () => this.club.hasValue() && this.club.value().ownerId === this.auth.user()?.id,
  );
  protected readonly canModerate = computed(
    () => this.isOwner() || (this.club.hasValue() && this.club.value().role === 'Moderator'),
  );

  // The server sends the entries from the newest to the oldest outing, so the page only has to
  // start a new year or month whenever the date of the next entry changes it.
  protected readonly years = computed(() => {
    const years: { year: string; months: { month: string; entries: ChronicleEntryDto[] }[] }[] = [];
    for (const entry of this.chronicle.value()?.items ?? []) {
      const year = entry.outingDate.slice(0, 4);
      const month = new Date(entry.outingDate).toLocaleDateString('en-US', {
        month: 'long',
        timeZone: 'UTC',
      });

      let lastYear = years.at(-1);
      if (lastYear === undefined || lastYear.year !== year) {
        lastYear = { year, months: [] };
        years.push(lastYear);
      }

      let lastMonth = lastYear.months.at(-1);
      if (lastMonth === undefined || lastMonth.month !== month) {
        lastMonth = { month, entries: [] };
        lastYear.months.push(lastMonth);
      }

      lastMonth.entries.push(entry);
    }
    return years;
  });

  protected readonly pending = signal(false);
  protected readonly commandError = signal<string | null>(null);
  // The entry whose card asks the user to confirm the delete, or the removal of themselves; a
  // card shows only one of the two confirmations at a time.
  protected readonly confirmingDeleteId = signal<string | null>(null);
  protected readonly confirmingRemoveMeId = signal<string | null>(null);

  // "Dec 8, 2026"
  protected date(outingDate: string): string {
    return new Date(outingDate).toLocaleDateString('en-US', {
      day: 'numeric',
      month: 'short',
      year: 'numeric',
      timeZone: 'UTC',
    });
  }

  protected participantNames(entry: ChronicleEntryDto): string {
    return entry.participants.map((participant) => participant.displayName).join(', ');
  }

  // The author edits their entry while they are still the owner or a moderator.
  protected canEdit(entry: ChronicleEntryDto): boolean {
    return entry.authorId === this.auth.user()?.id && this.canModerate();
  }

  // The author deletes their entry while they still have a role; the owner deletes an entry
  // whose author is no longer the owner or a moderator.
  protected canDelete(entry: ChronicleEntryDto): boolean {
    return this.canEdit(entry) || (this.isOwner() && !this.hasRole(entry.authorId));
  }

  // Hiding the button is only display; the server lets a user remove only themselves.
  protected isParticipant(entry: ChronicleEntryDto): boolean {
    return entry.participants.some((participant) => participant.userId === this.auth.user()?.id);
  }

  protected askToDelete(entryId: string): void {
    this.confirmingRemoveMeId.set(null);
    this.confirmingDeleteId.set(entryId);
  }

  protected askToRemoveMe(entryId: string): void {
    this.confirmingDeleteId.set(null);
    this.confirmingRemoveMeId.set(entryId);
  }

  protected async delete(entryId: string): Promise<void> {
    this.commandError.set(null);
    this.confirmingDeleteId.set(null);
    this.pending.set(true);
    try {
      await this.clubChronicle.delete(this.id(), entryId);
      this.chronicle.reload();
    } catch (failure) {
      this.commandError.set(serverMessage(failure, 'Could not delete the entry.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async removeMe(entryId: string): Promise<void> {
    this.commandError.set(null);
    this.confirmingRemoveMeId.set(null);
    this.pending.set(true);
    try {
      await this.clubChronicle.removeMe(this.id(), entryId);
      this.chronicle.reload();
    } catch (failure) {
      this.commandError.set(serverMessage(failure, 'Could not remove you from the entry.'));
    } finally {
      this.pending.set(false);
    }
  }

  // A new filter starts from the newest entries of that kind.
  protected setFilter(kind: EntryKind | null): void {
    this.commandError.set(null);
    this.page.set(1);
    this.filter.set({ kind });
  }

  protected hasNextPage(): boolean {
    return this.page() * PAGE_SIZE < (this.chronicle.value()?.totalCount ?? 0);
  }

  protected previousPage(): void {
    this.commandError.set(null);
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.commandError.set(null);
    this.page.update((page) => page + 1);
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
