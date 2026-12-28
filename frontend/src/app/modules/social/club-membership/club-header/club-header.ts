import { Component, input } from '@angular/core';
import { MemberRole } from '../../api/social-api-types';

// The top of every page of one club: its cover and its name. The About page also shows the
// description, the number of members and the user's role in the club; the other pages leave
// them out. The links between the pages stand under it, in ClubTabs.
@Component({
  selector: 'app-club-header',
  styleUrl: './club-header.scss',
  templateUrl: './club-header.html',
})
export class ClubHeader {
  readonly name = input.required<string>();
  readonly images = input.required<string[]>();
  readonly description = input<string | null>(null);
  readonly memberCount = input<number | null>(null);
  // Null for a user who is not a member.
  readonly role = input<MemberRole | null>(null);
}
