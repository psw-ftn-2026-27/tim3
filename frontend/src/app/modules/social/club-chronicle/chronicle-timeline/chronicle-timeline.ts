import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { ChronicleEntryDto, ChronicleMonthDto, ClubDetailsDto } from '../../api/social-api-types';
import { ClubHeader } from '../../club-membership/club-header/club-header';
import { ClubTabs } from '../../club-membership/club-tabs/club-tabs';
import { LeadStory } from '../lead-story/lead-story';
import { NewsEdition } from '../news-edition/news-edition';
import { NewsMasthead } from '../news-masthead/news-masthead';
import { SportsColumn } from '../sports-column/sports-column';
import { StoryTeaser } from '../story-teaser/story-teaser';

// The server returns at most this many entries at once; a month of one club holds far fewer.
const MONTH_SIZE = 100;
const SEARCH_PAGE_SIZE = 20;

// The club's chronicle, shown as its news: one month at a time, like an edition of a newspaper.
@Component({
  imports: [
    ClubHeader,
    ClubTabs,
    FormField,
    LeadStory,
    NewsEdition,
    NewsMasthead,
    RouterLink,
    SportsColumn,
    StoryTeaser,
  ],
  selector: 'app-chronicle-timeline',
  styleUrl: './chronicle-timeline.scss',
  templateUrl: './chronicle-timeline.html',
})
export class ChronicleTimeline {
  private readonly auth = inject(Auth);

  readonly id = input.required<string>();

  // The club tells the page who the owner and the moderators are, so it can show "Write a story".
  protected readonly club = httpResource<ClubDetailsDto>(() => `/api/social/clubs/${this.id()}`);

  // Only months that have stories can be leafed through, from the newest; the page opens on the newest.
  protected readonly months = httpResource<ChronicleMonthDto[]>(
    () => `/api/social/clubs/${this.id()}/chronicle/months`,
  );
  protected readonly monthIndex = signal(0);
  protected readonly month = computed(() =>
    this.months.hasValue() ? (this.months.value()[this.monthIndex()] ?? null) : null,
  );

  protected readonly monthEntries = httpResource<PageResult<ChronicleEntryDto>>(() => {
    const month = this.month();
    if (month === null || this.searchedText() !== null) {
      return undefined;
    }
    return `/api/social/clubs/${this.id()}/chronicle?year=${month.year}&month=${month.month}&pageSize=${MONTH_SIZE}`;
  });

  // The search looks through the stories of every month; while it is active the edition is hidden.
  private readonly searchModel = signal({ text: '' });
  protected readonly searchForm = form(this.searchModel);
  protected readonly searchedText = signal<string | null>(null);
  protected readonly searchPage = signal(1);

  protected readonly searchResults = httpResource<PageResult<ChronicleEntryDto>>(() => {
    const text = this.searchedText();
    if (text === null) {
      return undefined;
    }
    return `/api/social/clubs/${this.id()}/chronicle?text=${encodeURIComponent(text)}&page=${this.searchPage()}&pageSize=${SEARCH_PAGE_SIZE}`;
  });

  // "December 2026 · 3 stories"
  protected readonly editionLabel = computed(() => {
    const month = this.month();
    if (month === null) {
      return '';
    }
    const name = new Date(Date.UTC(month.year, month.month - 1, 1)).toLocaleDateString('en-US', {
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    });
    return `${name} · ${month.entryCount} ${month.entryCount === 1 ? 'story' : 'stories'}`;
  });

  // The server sends the stories from the newest, so the lead is the newest outing, or the newest
  // competition when the month has no outing. The other competitions go to Sports, the other outings below.
  private readonly entries = computed(() => this.monthEntries.value()?.items ?? []);
  protected readonly lead = computed(
    () => this.entries().find((entry) => entry.kind === 'Outing') ?? this.entries().at(0) ?? null,
  );
  protected readonly competitions = computed(() =>
    this.entries().filter((entry) => entry.kind === 'Competition' && entry !== this.lead()),
  );
  protected readonly otherStories = computed(() =>
    this.entries().filter((entry) => entry.kind === 'Outing' && entry !== this.lead()),
  );

  protected readonly clubErrorStatus = computed(() => {
    const failure = this.club.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // Hiding the button is only display; the server decides who may write a story.
  protected readonly canModerate = computed(() => {
    if (!this.club.hasValue()) {
      return false;
    }
    const club = this.club.value();
    return club.ownerId === this.auth.user()?.id || club.role === 'Moderator';
  });

  protected showOlder(): void {
    this.monthIndex.update((index) => index + 1);
  }

  protected showNewer(): void {
    this.monthIndex.update((index) => index - 1);
  }

  protected search(event: Event): void {
    event.preventDefault();
    const text = this.searchForm.text().value().trim();
    if (text === '') {
      return;
    }
    this.searchPage.set(1);
    this.searchedText.set(text);
  }

  protected clearSearch(): void {
    this.searchModel.set({ text: '' });
    this.searchedText.set(null);
  }

  protected hasNextSearchPage(): boolean {
    return this.searchPage() * SEARCH_PAGE_SIZE < (this.searchResults.value()?.totalCount ?? 0);
  }

  protected previousSearchPage(): void {
    this.searchPage.update((page) => page - 1);
  }

  protected nextSearchPage(): void {
    this.searchPage.update((page) => page + 1);
  }
}
