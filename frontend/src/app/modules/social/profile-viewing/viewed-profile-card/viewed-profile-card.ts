import { Component, computed, input, output } from '@angular/core';
import { ConnectionDto, ViewedProfileDto } from '../../api/social-api-types';

// The top of another user's profile: who they are, how the viewer is connected to them, and the
// button that fits the viewer's relation to them.
@Component({
  selector: 'app-viewed-profile-card',
  styleUrl: './viewed-profile-card.scss',
  templateUrl: './viewed-profile-card.html',
})
export class ViewedProfileCard {
  readonly profile = input.required<ViewedProfileDto>();
  // Null while the connection is unknown: it is still loading or could not load.
  readonly connection = input<ConnectionDto | null>(null);
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  readonly follow = output<void>();
  // Carries the id of the request.
  readonly cancelRequest = output<string>();
  readonly unfollow = output<void>();

  protected readonly connectionText = computed(() => {
    const connection = this.connection();
    const relation = this.profile().relation.kind;
    // The profile and the connection load separately, so an older connection may still be here
    // when the viewer already follows the person.
    if (connection === null || relation === 'Following' || relation === 'Self') {
      return null;
    }
    switch (connection.kind) {
      case 'SharedFollows':
        // The server hides the number when it would reveal who follows them.
        return connection.sharedFollowCount === null
          ? 'Followed by people in your network'
          : `Followed by ${connection.sharedFollowCount} people you follow`;
      case 'Distant':
        return 'You may know this person';
      case 'None':
        return null;
    }
  });

  // "Dec 8, 2026"
  protected date(iso: string): string {
    return new Date(iso).toLocaleDateString('en-US', {
      day: 'numeric',
      month: 'short',
      year: 'numeric',
    });
  }
}
