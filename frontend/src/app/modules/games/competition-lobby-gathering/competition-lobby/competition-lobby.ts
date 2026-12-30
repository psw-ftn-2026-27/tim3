import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, DestroyRef, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { UserPositionDto } from '../../../../shared/api/maps';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { CompetitionChallengeDto, LobbyDto, TeamNameDto } from '../../api/games-api-types';
import { CompetitionLobbyGathering } from '../competition-lobby-gathering';
import { LobbyTeamCard } from '../lobby-team-card/lobby-team-card';
import { TeamNameForm } from '../team-name-form/team-name-form';

const SECOND_MS = 1000;
const REFRESH_INTERVAL_MS = 5 * SECOND_MS;

@Component({
  imports: [LobbyTeamCard, LocationMap, RouterLink, TeamNameForm],
  selector: 'app-competition-lobby',
  styleUrl: './competition-lobby.scss',
  templateUrl: './competition-lobby.html',
})
export class CompetitionLobby {
  private readonly gathering = inject(CompetitionLobbyGathering);
  private readonly auth = inject(Auth);

  readonly id = input.required<string>();

  protected readonly lobby = httpResource<LobbyDto>(() => `/api/games/lobbies/${this.id()}`);

  protected readonly lobbyErrorStatus = computed(() => {
    const failure = this.lobby.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The last lobby the server sent. A failed refresh empties the resource, so the page keeps the
  // lobby here, and what the explorer is typing stays while the connection is down.
  protected readonly lastLobby = signal<LobbyDto | null>(null);
  // No session, no right or no lobby: another try would not help, so the page shows why.
  protected readonly loadFailed = computed(
    () =>
      this.lobby.error() !== undefined &&
      (this.lastLobby() === null || [401, 403, 404].includes(this.lobbyErrorStatus() ?? 0)),
  );
  protected readonly connectionLost = computed(
    () => this.lobby.error() !== undefined && !this.loadFailed(),
  );

  // The server sends how many seconds are left, not the time of the deadline, so a wrong clock on
  // this computer does not matter. The page turns them into a deadline by its own clock and counts down to it.
  private readonly deadline = signal<number | null>(null);
  private readonly now = signal(Date.now());
  private readonly secondsLeft = computed(() => {
    const deadline = this.deadline();
    return deadline === null ? null : Math.max(0, Math.ceil((deadline - this.now()) / SECOND_MS));
  });

  // "1:05:09", or "5:09" in the last hour.
  protected readonly timeLeft = computed(() => {
    const left = this.secondsLeft();
    if (left === null) {
      return null;
    }
    const hours = Math.floor(left / 3600);
    const minutes = Math.floor((left % 3600) / 60);
    const seconds = String(left % 60).padStart(2, '0');
    return hours > 0
      ? `${hours}:${String(minutes).padStart(2, '0')}:${seconds}`
      : `${minutes}:${seconds}`;
  });

  protected readonly explorerId = computed(() => this.auth.user()?.id ?? null);
  // The explorer among the lobby's players; null until they join.
  private readonly me = computed(
    () =>
      this.lastLobby()?.players.find((player) => player.explorerId === this.explorerId()) ?? null,
  );

  // Players and teams change only until the game begins.
  private readonly gameNotStarted = computed(() => {
    const state = this.lastLobby()?.state;
    return state === 'Waiting' || state === 'Countdown';
  });
  protected readonly canJoin = computed(() => this.gameNotStarted() && this.me() === null);
  protected readonly canLeave = computed(() => this.gameNotStarted() && this.me() !== null);
  protected readonly canStart = computed(
    () =>
      this.lastLobby()?.state === 'Waiting' &&
      this.me() !== null &&
      this.lastLobby()?.hostId === this.explorerId(),
  );
  protected readonly canClose = computed(
    () =>
      this.gameNotStarted() &&
      this.lastLobby()?.players.length === 0 &&
      this.lastLobby()?.openedBy === this.explorerId(),
  );

  protected readonly teams = computed(() => {
    const lobby = this.lastLobby();
    return (lobby?.teams ?? []).map((team) => ({
      team,
      members: (lobby?.players ?? []).filter((player) => player.teamId === team.id),
    }));
  });
  protected readonly playersWithoutTeam = computed(() =>
    (this.lastLobby()?.players ?? []).filter((player) => player.teamId === null),
  );

  // In a game of teams, whoever has no team when it begins does not take part.
  protected readonly leftOut = computed(
    () =>
      this.lastLobby()?.state === 'Playing' &&
      this.lastLobby()?.competition.type === 'Team' &&
      this.me()?.teamId === null,
  );

  // The map frames its pins again for every new array. The coordinates are read as plain numbers,
  // so an array is made only when they change and not on every refresh of the lobby.
  private readonly gatheringLatitude = computed(
    () => this.lastLobby()?.competition.gatheringLatitude ?? null,
  );
  private readonly gatheringLongitude = computed(
    () => this.lastLobby()?.competition.gatheringLongitude ?? null,
  );
  protected readonly gatheringLocations = computed<MapLocation[]>(() => {
    const latitude = this.gatheringLatitude();
    const longitude = this.gatheringLongitude();
    return latitude === null || longitude === null ? [] : [{ latitude, longitude }];
  });

  // The explorer's saved position. While it loads or when reading fails, the map draws no pin.
  protected readonly userPosition = httpResource<UserPositionDto>(
    () => '/api/maps/user-positions/me',
  );

  protected readonly position = computed<MapLocation | null>(() => {
    if (!this.userPosition.hasValue()) {
      return null;
    }
    const position = this.userPosition.value();
    return { latitude: position.latitude, longitude: position.longitude };
  });

  // Only 404 means the explorer has not set a position yet; 401 or 500 do not.
  protected readonly positionMissing = computed(() => {
    const failure = this.userPosition.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  protected readonly positionError = signal<string | null>(null);

  // The server accepts joining only from a position younger than 30 seconds. The one the explorer
  // set on this page is sent again before joining, so reading the page does not make it too old.
  private readonly positionSetHere = signal<MapLocation | null>(null);

  protected readonly pending = signal(false);
  // A failed join, leave, start or close, shown next to their buttons.
  protected readonly lobbyError = signal<string | null>(null);
  // A failed creation of a team, shown in its form.
  protected readonly createError = signal<string | null>(null);
  // A failed command on one team, shown on its card.
  protected readonly teamError = signal<{ teamId: string; message: string } | null>(null);

  protected readonly creatingTeam = signal(false);
  // The team whose card shows the form for its name.
  protected readonly renamingId = signal<string | null>(null);

  // Every second the page moves its countdown, and every 5 seconds, or as soon as the countdown
  // runs out, it reads the lobby again to show what others did. A closed lobby no longer changes.
  // The timer stops when the explorer leaves the page.
  constructor() {
    effect(() => {
      // The resource and not a command brings a refreshed lobby, so effect() keeps it and its deadline.
      if (this.lobby.hasValue()) {
        const lobby = this.lobby.value();
        const now = Date.now();
        this.lastLobby.set(lobby);
        this.now.set(now);
        this.deadline.set(lobby.secondsLeft === null ? null : now + lobby.secondsLeft * SECOND_MS);
      }
    });

    let lastRefresh = Date.now();
    const timer = setInterval(() => {
      const now = Date.now();
      this.now.set(now);

      const lobby = this.lastLobby();
      const due = now - lastRefresh >= REFRESH_INTERVAL_MS || this.secondsLeft() === 0;
      if (
        due &&
        lobby !== null &&
        lobby.state !== 'Closed' &&
        !this.loadFailed() &&
        !this.lobby.isLoading()
      ) {
        lastRefresh = now;
        this.lobby.reload();
      }
    }, SECOND_MS);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  protected typeLabel(challenge: CompetitionChallengeDto): string {
    switch (challenge.type) {
      case 'Quiz':
        return 'Quiz';
      case 'SocialChallenge':
        return 'Social challenge';
      case 'LocationChallenge':
        return 'Location challenge';
    }
  }

  // The pin moves only once the server has saved the position and the page has read it again.
  protected async setPosition(position: MapLocation): Promise<void> {
    this.positionError.set(null);
    try {
      await this.gathering.setPosition(position);
      this.positionSetHere.set(position);
      this.userPosition.reload();
    } catch (failure) {
      this.positionError.set(serverMessage(failure, 'Could not save your position.'));
    }
  }

  protected async join(): Promise<void> {
    await this.run(
      async () => {
        const position = this.positionSetHere();
        if (position !== null) {
          await this.gathering.setPosition(position);
        }
        await this.gathering.join(this.id());
      },
      (failure) => this.lobbyError.set(serverMessage(failure, 'Could not join the lobby.')),
    );
  }

  protected async leave(): Promise<void> {
    await this.run(
      () => this.gathering.leave(this.id()),
      (failure) => this.lobbyError.set(serverMessage(failure, 'Could not leave the lobby.')),
    );
  }

  protected async start(): Promise<void> {
    await this.run(
      () => this.gathering.start(this.id()),
      (failure) => this.lobbyError.set(serverMessage(failure, 'Could not start the competition.')),
    );
  }

  protected async close(): Promise<void> {
    await this.run(
      () => this.gathering.close(this.id()),
      (failure) => this.lobbyError.set(serverMessage(failure, 'Could not close the lobby.')),
    );
  }

  // The form and the button replace each other, so the focus moves to the new one.
  protected openCreateForm(): void {
    this.createError.set(null);
    this.creatingTeam.set(true);
    focusElement('team-name-new');
  }

  protected closeCreateForm(): void {
    this.creatingTeam.set(false);
    focusElement('create-team');
  }

  protected async createTeam(dto: TeamNameDto): Promise<void> {
    await this.run(
      async () => {
        await this.gathering.createTeam(this.id(), dto);
        this.closeCreateForm();
      },
      (failure) => this.createError.set(serverMessage(failure, 'Could not create the team.')),
    );
  }

  protected async joinTeam(teamId: string): Promise<void> {
    await this.run(
      () => this.gathering.joinTeam(this.id(), teamId),
      (failure) => this.showTeamError(teamId, failure, 'Could not join the team.'),
    );
  }

  protected async leaveTeam(teamId: string): Promise<void> {
    await this.run(
      () => this.gathering.leaveTeam(this.id()),
      (failure) => this.showTeamError(teamId, failure, 'Could not leave the team.'),
    );
  }

  protected openRenameForm(teamId: string): void {
    this.teamError.set(null);
    this.renamingId.set(teamId);
    focusElement('team-name-' + teamId);
  }

  protected closeRenameForm(teamId: string): void {
    this.teamError.set(null);
    this.renamingId.set(null);
    focusElement('rename-' + teamId);
  }

  protected async renameTeam(teamId: string, dto: TeamNameDto): Promise<void> {
    await this.run(
      async () => {
        await this.gathering.renameTeam(this.id(), teamId, dto);
        this.closeRenameForm(teamId);
      },
      (failure) => this.showTeamError(teamId, failure, 'Could not rename the team.'),
    );
  }

  private showTeamError(teamId: string, failure: unknown, fallback: string): void {
    this.teamError.set({ teamId, message: serverMessage(failure, fallback) });
  }

  // Runs one command, then reads the lobby again. It is read after a refusal too, because the usual
  // reason is that somebody else changed the lobby in the meantime.
  private async run(
    command: () => Promise<void>,
    showError: (failure: unknown) => void,
  ): Promise<void> {
    this.pending.set(true);
    this.lobbyError.set(null);
    this.createError.set(null);
    this.teamError.set(null);
    try {
      await command();
    } catch (failure) {
      showError(failure);
    } finally {
      this.pending.set(false);
      this.lobby.reload();
    }
  }
}
