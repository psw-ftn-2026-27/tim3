import { Component, computed, input, output, signal } from '@angular/core';
import { LobbyPlayerDto, LobbyTeamDto, TeamNameDto } from '../../api/games-api-types';
import { TeamNameForm } from '../team-name-form/team-name-form';

// How many members a card shows until "View all" expands it.
const SHOWN_MEMBERS = 3;

@Component({
  imports: [TeamNameForm],
  selector: 'app-lobby-team-card',
  styleUrl: './lobby-team-card.scss',
  templateUrl: './lobby-team-card.html',
})
export class LobbyTeamCard {
  readonly team = input.required<LobbyTeamDto>();
  readonly members = input.required<LobbyPlayerDto[]>();
  readonly maxSize = input.required<number | null>();
  // The logged-in explorer, who may be in this team or have made it.
  readonly explorerId = input.required<string | null>();
  // Whether the explorer may enter and leave teams: only from the lobby and before the game begins.
  readonly canChooseTeam = input(false);
  // Whether the form for the name replaces it.
  readonly renaming = input(false);
  readonly pending = input(false);
  // The message of a failed command on this team.
  readonly error = input<string | null>(null);

  readonly join = output<void>();
  readonly leave = output<void>();
  readonly renameRequested = output<void>();
  readonly rename = output<TeamNameDto>();
  readonly renameCancelled = output<void>();

  protected readonly isMyTeam = computed(() =>
    this.members().some((member) => member.explorerId === this.explorerId()),
  );
  // Only the maker renames the team, while in it and before the game begins.
  protected readonly canRename = computed(
    () => this.canChooseTeam() && this.isMyTeam() && this.team().createdBy === this.explorerId(),
  );

  protected readonly expanded = signal(false);
  protected readonly hasMore = computed(() => this.members().length > SHOWN_MEMBERS);
  protected readonly shownMembers = computed(() =>
    this.expanded() ? this.members() : this.members().slice(0, SHOWN_MEMBERS),
  );
}
