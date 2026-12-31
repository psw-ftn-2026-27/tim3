import { Component, input } from '@angular/core';
import { CompetitionType, RaceParticipantDto } from '../../api/games-api-types';

// The players or teams of a race, in the order the server ranks them.
@Component({
  selector: 'app-race-standings',
  styleUrl: './race-standings.scss',
  templateUrl: './race-standings.html',
})
export class RaceStandings {
  readonly participants = input.required<RaceParticipantDto[]>();
  readonly competitionType = input.required<CompetitionType>();
  readonly challengeCount = input.required<number>();

  protected formatTime(iso: string): string {
    return new Date(iso).toLocaleString('en-GB');
  }
}
