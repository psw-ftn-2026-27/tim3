import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { SocialChallengeExecutionDto } from '../../api/games-api-types';

// The state of a social challenge's execution. Shown on the social challenge page and in a race,
// where a challenge brings no XP of its own.
@Component({
  imports: [LocationMap, RouterLink],
  selector: 'app-social-gathering',
  styleUrl: './social-gathering.scss',
  templateUrl: './social-gathering.html',
})
export class SocialGathering {
  readonly execution = input.required<SocialChallengeExecutionDto>();
  readonly position = input.required<MapLocation | null>();
  readonly positionMissing = input.required<boolean>();
  readonly positionError = input.required<string | null>();
  readonly inRace = input(false);

  readonly positionSet = output<MapLocation>();
}
