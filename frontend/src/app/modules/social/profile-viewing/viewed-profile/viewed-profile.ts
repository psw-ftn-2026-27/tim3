import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { ConnectionDto, ViewedProfileDto } from '../../api/social-api-types';
import { EarnedIdentity } from '../earned-identity/earned-identity';
import { ProfileViewing } from '../profile-viewing';
import { ViewedProfileCard } from '../viewed-profile-card/viewed-profile-card';

@Component({
  imports: [RouterLink, EarnedIdentity, ViewedProfileCard],
  selector: 'app-viewed-profile',
  styleUrl: './viewed-profile.scss',
  templateUrl: './viewed-profile.html',
})
export class ViewedProfile {
  private readonly profileViewing = inject(ProfileViewing);

  readonly userId = input.required<string>();

  protected readonly profile = httpResource<ViewedProfileDto>(
    () => `/api/social/profiles/${this.userId()}`,
  );

  protected readonly profileErrorStatus = computed(() => {
    const failure = this.profile.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The connection loads on its own, so when it is slow or fails the profile still works.
  private readonly connectionResource = httpResource<ConnectionDto>(
    () => `/api/social/profiles/${this.userId()}/connection`,
  );
  // The value of a failed request cannot be read, so hasValue() is asked first.
  protected readonly connection = computed(() =>
    this.connectionResource.hasValue() ? this.connectionResource.value() : null,
  );

  private readonly commandRunning = signal(false);
  // The buttons also wait for the reload after a command, because until then they are the old ones.
  protected readonly pending = computed(() => this.commandRunning() || this.profile.isLoading());

  // The page stays open when only the user in the address changes, so the message remembers whose
  // profile it belongs to and is not shown on another one.
  private readonly failedCommand = signal<{ userId: string; message: string } | null>(null);
  protected readonly commandError = computed(() => {
    const failed = this.failedCommand();
    return failed?.userId === this.userId() ? failed.message : null;
  });

  protected async follow(): Promise<void> {
    await this.run(
      () => this.profileViewing.follow({ recipientId: this.userId() }),
      'Could not send the follow request.',
    );
  }

  protected async cancelRequest(requestId: string): Promise<void> {
    await this.run(
      () => this.profileViewing.cancelRequest(requestId),
      'Could not cancel the follow request.',
    );
  }

  protected async unfollow(): Promise<void> {
    await this.run(
      () => this.profileViewing.unfollow(this.userId()),
      'Could not unfollow the user.',
    );
  }

  private async run(command: () => Promise<void>, failureMessage: string): Promise<void> {
    const userId = this.userId();
    this.failedCommand.set(null);
    this.commandRunning.set(true);
    // The clicked button is disabled and then replaced, so the focus moves to the row around it.
    focusElement('profile-relation');
    try {
      await command();
    } catch (failure) {
      this.failedCommand.set({ userId, message: serverMessage(failure, failureMessage) });
    } finally {
      this.commandRunning.set(false);
      this.profile.reload();
      this.connectionResource.reload();
    }
  }
}
