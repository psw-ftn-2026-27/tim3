import { Component, computed, input } from '@angular/core';

// A person in a circle: their profile picture, or the initials of their name without one. The name
// stands beside or under the circle, so the circle is hidden from screen readers.
@Component({
  selector: 'app-member-avatar',
  styleUrl: './member-avatar.scss',
  templateUrl: './member-avatar.html',
  host: {
    '[class.large]': "size() === 'large'",
    '[class.owner]': 'owner()',
    'aria-hidden': 'true',
  },
})
export class MemberAvatar {
  readonly name = input.required<string>();
  readonly avatarUrl = input.required<string | null>();
  readonly size = input<'small' | 'large'>('small');
  // The owner's circle has a gold frame.
  readonly owner = input(false);

  // "fourth.explorer" becomes "FE".
  protected readonly initials = computed(() =>
    this.name()
      .split(/[.\s_-]+/)
      .filter((part) => part.length > 0)
      .slice(0, 2)
      .map((part) => part.charAt(0).toUpperCase())
      .join(''),
  );
}
