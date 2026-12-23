import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

export type ClubPage = 'about' | 'members' | 'chronicle';

// The top of every page of one club: its cover, its name and the links between its pages.
@Component({
  imports: [RouterLink],
  selector: 'app-club-header',
  styleUrl: './club-header.scss',
  templateUrl: './club-header.html',
})
export class ClubHeader {
  readonly clubId = input.required<string>();
  readonly name = input.required<string>();
  readonly images = input.required<string[]>();
  readonly current = input.required<ClubPage>();
  // Join requests that wait for the owner or a moderator; the Members tab shows their number.
  readonly waitingRequests = input(0);
}
