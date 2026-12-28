import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

export type ClubPage = 'about' | 'members' | 'chronicle';

// The links between the pages of one club, under its header. A page that has its own buttons
// for the club puts them in the same row, beside the tabs.
@Component({
  imports: [RouterLink],
  selector: 'app-club-tabs',
  styleUrl: './club-tabs.scss',
  templateUrl: './club-tabs.html',
})
export class ClubTabs {
  readonly clubId = input.required<string>();
  readonly current = input.required<ClubPage>();
  // Join requests that wait for the owner or a moderator; the Members tab shows their number.
  readonly waitingRequests = input(0);
}
