import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ConnectedUserDto,
  FollowSuggestionDto,
  FollowSuggestionsDto,
  FoundUserDto,
  IncomingFollowRequestDto,
  MyIdentityDto,
  ProfileSummaryDto,
  SentFollowRequestDto,
  ViewedProfileDto,
} from '../../api/social-api-types';
import { EarnedIdentity } from '../../profile-viewing/earned-identity/earned-identity';
import { FollowManagement } from '../follow-management';
import { ListPaging } from '../list-paging/list-paging';
import { ProfileLoadError } from '../profile-load-error/profile-load-error';

const PAGE_SIZE = 20;

type ProfileSection = 'followers' | 'following' | 'sent' | 'find';

@Component({
  imports: [EarnedIdentity, FormField, ListPaging, ProfileLoadError, RouterLink],
  selector: 'app-profile',
  styleUrl: './profile.scss',
  templateUrl: './profile.html',
})
export class Profile {
  private readonly followManagement = inject(FollowManagement);
  private readonly auth = inject(Auth);

  // The section the route opens with (social.routes.ts); a click on a tab opens another one.
  readonly startSection = input<ProfileSection>('followers');
  private readonly chosenSection = signal<ProfileSection | null>(null);
  protected readonly section = computed(() => this.chosenSection() ?? this.startSection());
  protected readonly page = signal(1);
  protected readonly pageSize = PAGE_SIZE;

  protected readonly currentUserId = computed(() => this.auth.user()?.id ?? null);
  // The server names a user by the part of the email before "@".
  protected readonly username = computed(() => this.auth.user()?.email.split('@')[0] ?? '');

  // The owner's own identity, previewed at the top; edited on /social/profile/edit.
  protected readonly identity = httpResource<MyIdentityDto>(() => '/api/social/profile/identity');

  protected readonly summary = httpResource<ProfileSummaryDto>(() => '/api/social/profile/summary');
  protected readonly summaryErrorStatus = computed(() => {
    const failure = this.summary.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // Requests wait for an answer, so they load at once and stand above everything else.
  protected readonly incomingPage = signal(1);
  protected readonly incoming = httpResource<PageResult<IncomingFollowRequestDto>>(
    () => `/api/social/follow-requests/incoming?page=${this.incomingPage()}&pageSize=${PAGE_SIZE}`,
  );

  // The owner's own earned identity, shown at the bottom. The profile-view endpoint composes it
  // from Exploration and Games; asked for one's own id, the owner sees every segment.
  protected readonly earned = httpResource<ViewedProfileDto>(() => {
    const userId = this.currentUserId();
    return userId === null ? undefined : `/api/social/profiles/${userId}`;
  });

  // Each list loads only while its section is open.
  protected readonly followers = httpResource<PageResult<ConnectedUserDto>>(() =>
    this.section() === 'followers'
      ? `/api/social/profile/followers?page=${this.page()}&pageSize=${PAGE_SIZE}`
      : undefined,
  );

  protected readonly followersErrorStatus = computed(() => {
    const failure = this.followers.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly following = httpResource<PageResult<ConnectedUserDto>>(() =>
    this.section() === 'following'
      ? `/api/social/profile/following?page=${this.page()}&pageSize=${PAGE_SIZE}`
      : undefined,
  );

  protected readonly followingErrorStatus = computed(() => {
    const failure = this.following.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly sent = httpResource<PageResult<SentFollowRequestDto>>(() =>
    this.section() === 'sent'
      ? `/api/social/follow-requests/sent?page=${this.page()}&pageSize=${PAGE_SIZE}`
      : undefined,
  );

  protected readonly sentErrorStatus = computed(() => {
    const failure = this.sent.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly pending = signal(false);
  protected readonly rowError = signal<{ rowId: string; message: string } | null>(null);

  protected readonly searchForm = form(signal({ text: '' }), (path) => {
    required(path.text, { message: 'Enter a username.' });
  });
  protected readonly searchedText = signal<string | null>(null);

  protected readonly found = httpResource<PageResult<FoundUserDto>>(() => {
    const text = this.searchedText();
    if (this.section() !== 'find' || text === null) {
      return undefined;
    }
    return `/api/social/users?text=${encodeURIComponent(text)}&page=${this.page()}&pageSize=${PAGE_SIZE}`;
  });

  protected readonly foundErrorStatus = computed(() => {
    const failure = this.found.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  private readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  protected readonly suggestions = httpResource<FollowSuggestionsDto>(() =>
    this.isExplorer() && this.section() === 'find' ? '/api/social/follow-suggestions' : undefined,
  );

  protected readonly suggestionsErrorStatus = computed(() => {
    const failure = this.suggestions.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly suggestionError = signal<string | null>(null);

  // A followed person leaves the suggestions, so the confirmation above them names the person.
  private readonly followedSuggestion = signal<FollowSuggestionDto | null>(null);

  // The follow command does not say whether the request was accepted at once (the person already
  // follows the user). The sent requests do, newest first.
  private readonly requestsAfterFollow = httpResource<PageResult<SentFollowRequestDto>>(() =>
    this.followedSuggestion() === null
      ? undefined
      : `/api/social/follow-requests/sent?page=1&pageSize=${PAGE_SIZE}`,
  );

  protected readonly followedMessage = computed(() => {
    const person = this.followedSuggestion();
    if (person === null || this.requestsAfterFollow.isLoading()) {
      return null;
    }
    const requests = this.requestsAfterFollow.hasValue()
      ? this.requestsAfterFollow.value().items
      : [];
    const request = requests.find((sent) => sent.recipientId === person.userId);
    return request?.status === 'Accepted'
      ? `You now follow ${person.displayName}.`
      : `Request sent to ${person.displayName}.`;
  });

  protected open(section: ProfileSection): void {
    this.clearMessages();
    this.page.set(1);
    this.chosenSection.set(section);
  }

  protected goToPage(page: number): void {
    this.clearMessages();
    this.page.set(page);
  }

  protected search(event: Event): void {
    event.preventDefault();
    const text = this.searchForm.text().value().trim();
    if (text === '') {
      return;
    }
    this.goToPage(1);
    this.searchedText.set(text);
  }

  protected async follow(user: FoundUserDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.followManagement.follow({ recipientId: user.userId });
    } catch (failure) {
      this.rowError.set({
        rowId: user.userId,
        message: `${user.displayName}: ${serverMessage(failure, 'Could not send the follow request.')}`,
      });
    } finally {
      this.pending.set(false);
      this.reloadAll();
    }
  }

  protected async followSuggestion(person: FollowSuggestionDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.followManagement.follow({ recipientId: person.userId });
      this.followedSuggestion.set(person);
    } catch (failure) {
      this.suggestionError.set(
        `${person.displayName}: ${serverMessage(failure, 'Could not send the follow request.')}`,
      );
    } finally {
      this.pending.set(false);
      this.reloadAll();
    }
  }

  protected async dismissSuggestion(person: FollowSuggestionDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.followManagement.dismissSuggestion(person.userId);
    } catch {
      this.suggestionError.set('Could not dismiss the suggestion.');
    } finally {
      this.pending.set(false);
      this.suggestions.reload();
    }
  }

  // Why a person is suggested. The server hides the number of shared follows when it would
  // reveal who follows them.
  protected reasons(person: FollowSuggestionDto): string[] {
    const reasons: string[] = [];
    if (person.sharedFollowCount !== null) {
      reasons.push(`Followed by ${person.sharedFollowCount} people you follow`);
    } else if (person.hasSharedFollows) {
      reasons.push('Followed by people in your network');
    }
    if (person.sharedClubNames.length > 0) {
      reasons.push(`You are both in ${person.sharedClubNames.join(', ')}`);
    }
    return reasons;
  }

  protected async cancelFound(user: FoundUserDto, requestId: string): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.followManagement.cancel(requestId);
    } catch (failure) {
      this.rowError.set({
        rowId: user.userId,
        message: `${user.displayName}: ${serverMessage(failure, 'Could not cancel the follow request.')}`,
      });
    } finally {
      this.pending.set(false);
      this.reloadAll();
    }
  }

  protected async remove(user: ConnectedUserDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.followManagement.removeFollower(user.userId);
    } catch (failure) {
      this.rowError.set({
        rowId: user.userId,
        message: `${user.displayName}: ${serverMessage(failure, 'Could not remove the follower.')}`,
      });
    } finally {
      this.pending.set(false);
      this.reloadAll();
    }
  }

  protected async unfollow(user: ConnectedUserDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.followManagement.unfollow(user.userId);
    } catch (failure) {
      this.rowError.set({
        rowId: user.userId,
        message: `${user.displayName}: ${serverMessage(failure, 'Could not unfollow the user.')}`,
      });
    } finally {
      this.pending.set(false);
      this.reloadAll();
    }
  }

  protected async cancel(request: SentFollowRequestDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.followManagement.cancel(request.id);
    } catch (failure) {
      this.rowError.set({
        rowId: request.id,
        message: `${request.recipientDisplayName}: ${serverMessage(failure, 'Could not cancel the follow request.')}`,
      });
    } finally {
      this.pending.set(false);
      this.reloadAll();
    }
  }

  protected async accept(request: IncomingFollowRequestDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.followManagement.accept(request.id);
    } catch (failure) {
      this.rowError.set({
        rowId: request.id,
        message: `${request.senderDisplayName}: ${serverMessage(failure, 'Could not accept the follow request.')}`,
      });
    } finally {
      this.pending.set(false);
      this.reloadAll();
    }
  }

  protected async reject(request: IncomingFollowRequestDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.followManagement.reject(request.id);
    } catch (failure) {
      this.rowError.set({
        rowId: request.id,
        message: `${request.senderDisplayName}: ${serverMessage(failure, 'Could not reject the follow request.')}`,
      });
    } finally {
      this.pending.set(false);
      this.reloadAll();
    }
  }

  // "Dec 8, 2026"
  protected date(iso: string): string {
    return new Date(iso).toLocaleDateString('en-US', {
      day: 'numeric',
      month: 'short',
      year: 'numeric',
    });
  }

  private clearMessages(): void {
    this.rowError.set(null);
    this.suggestionError.set(null);
    this.followedSuggestion.set(null);
  }

  // Accepting adds a follower, so every command reloads both counts and the open list.
  private reloadAll(): void {
    this.summary.reload();
    this.followers.reload();
    this.following.reload();
    this.sent.reload();
    this.incoming.reload();
    this.found.reload();
    this.suggestions.reload();
  }
}
