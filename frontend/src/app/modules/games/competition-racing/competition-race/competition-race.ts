import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, DestroyRef, computed, effect, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { UserPositionDto } from '../../../../shared/api/maps';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ChainChallengeType,
  LocationChallengeHuntDto,
  PlayQuestionDto,
  QuizPlayDto,
  RaceChallengeDto,
  RaceDto,
  SocialChallengeExecutionDto,
} from '../../api/games-api-types';
import { Countdown } from '../../competition-lobby-gathering/countdown/countdown';
import { HuntBoard } from '../../location-challenge-solving/hunt-board/hunt-board';
import {
  QuizQuestion,
  SentAnswer,
  ShownQuestion,
  shownQuestion,
} from '../../quiz-playing/quiz-question/quiz-question';
import { SocialGathering } from '../../social-challenge-playing/social-gathering/social-gathering';
import { CompetitionRacing } from '../competition-racing';
import { RaceStandings } from '../race-standings/race-standings';

const SECOND_MS = 1000;
const REFRESH_INTERVAL_MS = 5 * SECOND_MS;
const REPORT_INTERVAL_MS = 10 * SECOND_MS;

@Component({
  imports: [
    Countdown,
    HuntBoard,
    LocationMap,
    QuizQuestion,
    RaceStandings,
    RouterLink,
    SocialGathering,
  ],
  selector: 'app-competition-race',
  styleUrl: './competition-race.scss',
  templateUrl: './competition-race.html',
})
export class CompetitionRace {
  private readonly racing = inject(CompetitionRacing);
  private readonly router = inject(Router);

  // The id of the lobby the race grew out of.
  readonly id = input.required<string>();

  protected readonly race = httpResource<RaceDto>(() => `/api/games/lobbies/${this.id()}/race`);

  protected readonly raceErrorStatus = computed(() => {
    const failure = this.race.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The last race the server sent. A failed refresh empties the resource, so the page keeps the
  // race here, and the explorer stays in the open challenge while the connection is down.
  protected readonly lastRace = signal<RaceDto | null>(null);
  // Another try would not help (no session, no right, no lobby, a game that has not begun), so the page shows why.
  protected readonly loadFailed = computed(
    () =>
      this.race.error() !== undefined &&
      (this.lastRace() === null || [400, 401, 403, 404].includes(this.raceErrorStatus() ?? 0)),
  );
  protected readonly connectionLost = computed(
    () => this.race.error() !== undefined && !this.loadFailed(),
  );

  // The server sends how many seconds are left, so a wrong clock on this computer does not matter.
  // The page turns them into a deadline by its own clock and counts down to it.
  private readonly deadline = signal<number | null>(null);
  private readonly now = signal(Date.now());
  protected readonly secondsLeft = computed(() => {
    const deadline = this.deadline();
    return deadline === null ? null : Math.max(0, Math.ceil((deadline - this.now()) / SECOND_MS));
  });

  // Once somebody has finished, the time left is the timer they started.
  protected readonly timerStarted = computed(
    () => this.lastRace()?.participants.some((participant) => participant.place === 1) ?? false,
  );

  // The row of the explorer or their team; null for one who does not take part.
  protected readonly mine = computed(
    () => this.lastRace()?.participants.find((participant) => participant.isMine) ?? null,
  );

  // The pins of the chain. The map frames its pins again for every new array and the chain does not
  // change during a race, so the array is made once and not on every refresh.
  protected readonly locations = signal<MapLocation[]>([]);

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

  // The server accepts a start only from a position younger than 30 seconds. The one the explorer
  // set on this page is sent again before every start, so reading the page does not make it too old.
  private readonly positionSetHere = signal<MapLocation | null>(null);

  // The challenge being solved, null while the page shows the list. It does not come from the race,
  // because every refresh of the race would then read the challenge again.
  protected readonly opened = signal<{ id: string; type: ChainChallengeType } | null>(null);
  // The open challenge as the race sees it, so also solved by a teammate.
  protected readonly openedInRace = computed(
    () =>
      this.lastRace()?.challenges.find((challenge) => challenge.id === this.opened()?.id) ?? null,
  );

  // Only the resource of the open challenge's type is read.
  protected readonly quizPlay = httpResource<QuizPlayDto>(() => {
    const opened = this.opened();
    return opened?.type === 'Quiz'
      ? `/api/games/quizzes/${opened.id}/play?lobbyId=${this.id()}`
      : undefined;
  });
  protected readonly hunt = httpResource<LocationChallengeHuntDto>(() => {
    const opened = this.opened();
    return opened?.type === 'LocationChallenge'
      ? `/api/games/location-challenges/solving/${opened.id}?lobbyId=${this.id()}`
      : undefined;
  });
  protected readonly execution = httpResource<SocialChallengeExecutionDto>(() => {
    const opened = this.opened();
    return opened?.type === 'SocialChallenge'
      ? `/api/games/social-challenges/${opened.id}/execution?lobbyId=${this.id()}`
      : undefined;
  });
  // The last state the server sent, so the page goes on reporting while the connection is down.
  protected readonly lastExecution = signal<SocialChallengeExecutionDto | null>(null);

  protected readonly challengeLoadFailed = computed(
    () =>
      this.quizPlay.error() !== undefined ||
      this.hunt.error() !== undefined ||
      (this.execution.error() !== undefined && this.lastExecution() === null),
  );

  // The question just answered.
  private readonly sent = signal<SentAnswer | null>(null);
  // The position the explorer has moved to with Next, null until the first Next.
  private readonly reachedPosition = signal<number | null>(null);
  protected readonly shown = computed<ShownQuestion | null>(() =>
    this.quizPlay.hasValue()
      ? shownQuestion(
          this.quizPlay.value(),
          this.sent(),
          this.quizPlay.isLoading(),
          this.reachedPosition(),
        )
      : null,
  );

  protected readonly pending = signal(false);
  // A refused start, shown next to the challenge the explorer clicked.
  protected readonly startError = signal<{ challengeId: string; message: string } | null>(null);
  // A refused step in the open challenge.
  protected readonly challengeError = signal<string | null>(null);
  protected readonly challengeSuccess = signal<string | null>(null);
  protected readonly leaveError = signal<string | null>(null);
  protected readonly confirmingLeave = signal(false);

  // Every second the page moves its countdown. Every 5 seconds, or as soon as the time runs out, it
  // reads the race again, and every 10 seconds it reports the position for an open social challenge.
  // A closed race no longer changes. The timer stops when the explorer leaves the page.
  constructor() {
    effect(() => {
      // The resource and not a command brings a refreshed race, so effect() keeps it and its deadline.
      if (this.race.hasValue()) {
        this.keepRace(this.race.value());
      }
    });
    effect(() => {
      if (this.execution.hasValue()) {
        this.lastExecution.set(this.execution.value());
      }
    });

    let lastRefresh = Date.now();
    let lastReport = Date.now();
    const timer = setInterval(() => {
      const now = Date.now();
      this.now.set(now);
      if (this.lastRace()?.state !== 'Playing' || this.loadFailed()) {
        return;
      }

      const refreshDue = now - lastRefresh >= REFRESH_INTERVAL_MS || this.secondsLeft() === 0;
      if (refreshDue && !this.race.isLoading()) {
        lastRefresh = now;
        this.race.reload();
      }
      if (now - lastReport >= REPORT_INTERVAL_MS) {
        lastReport = now;
        void this.report();
      }
    }, SECOND_MS);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  // A notification can lead from one race to another on this same page, so another lobby starts it over.
  private keepRace(race: RaceDto): void {
    if (this.lastRace()?.lobbyId !== race.lobbyId) {
      this.locations.set(this.locationsOf(race.challenges));
      this.opened.set(null);
      this.startError.set(null);
      this.leaveError.set(null);
      this.confirmingLeave.set(false);
    }
    const now = Date.now();
    this.lastRace.set(race);
    this.now.set(now);
    this.deadline.set(race.secondsLeft === null ? null : now + race.secondsLeft * SECOND_MS);
  }

  private locationsOf(challenges: RaceChallengeDto[]): MapLocation[] {
    const locations: MapLocation[] = [];
    for (const challenge of challenges) {
      if (challenge.latitude !== null && challenge.longitude !== null) {
        locations.push({ latitude: challenge.latitude, longitude: challenge.longitude });
      }
    }
    return locations;
  }

  protected typeLabel(type: ChainChallengeType): string {
    switch (type) {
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
      await this.racing.setPosition(position);
      this.positionSetHere.set(position);
      this.userPosition.reload();
    } catch (failure) {
      this.positionError.set(serverMessage(failure, 'Could not save your position.'));
    }
  }

  // Starts or resumes the challenge by the rules of its type and shows it in place of the list. For
  // the quiz that is already open this starts a new pass, with the incorrect answers only.
  protected async open(challenge: { id: string; type: ChainChallengeType }): Promise<void> {
    this.pending.set(true);
    this.startError.set(null);
    this.challengeError.set(null);
    this.challengeSuccess.set(null);
    try {
      const position = this.positionSetHere();
      if (position !== null) {
        await this.racing.setPosition(position);
      }
      switch (challenge.type) {
        case 'Quiz':
          await this.racing.activateQuiz(challenge.id, this.id());
          break;
        case 'SocialChallenge':
          await this.racing.activateSocialChallenge(challenge.id, this.id());
          break;
        case 'LocationChallenge':
          await this.racing.activateLocationChallenge(challenge.id, this.id());
          break;
      }
      this.sent.set(null);
      this.reachedPosition.set(null);
      this.lastExecution.set(null);
      // A new object, so the resource reads the challenge again even when it is already open.
      this.opened.set({ id: challenge.id, type: challenge.type });
      focusElement('opened-challenge');
    } catch (failure) {
      this.startError.set({
        challengeId: challenge.id,
        message: serverMessage(failure, 'Could not start the challenge.'),
      });
    } finally {
      this.pending.set(false);
      this.race.reload();
    }
  }

  protected backToList(challengeId: string): void {
    this.opened.set(null);
    this.startError.set(null);
    this.race.reload();
    focusElement('challenge-' + challengeId);
  }

  protected reloadChallenge(): void {
    this.quizPlay.reload();
    this.hunt.reload();
    this.execution.reload();
  }

  protected async answer(
    quizId: string,
    question: PlayQuestionDto,
    answerIndex: number,
  ): Promise<void> {
    await this.solve(async () => {
      await this.racing.submitAnswer(quizId, this.id(), { questionId: question.id, answerIndex });
      this.sent.set({ question, chosenAnswerIndex: answerIndex });
    }, 'Could not send the answer.');
  }

  // Next is the only way to the following question, so the explorer reads each result first.
  protected next(position: number): void {
    this.sent.set(null);
    this.reachedPosition.set(position + 1);
  }

  protected async checkLocation(challengeId: string): Promise<void> {
    await this.solve(async () => {
      await this.racing.checkLocation(challengeId, this.id());
      this.challengeSuccess.set('You discovered a hidden point.');
    }, 'Could not check your location.');
  }

  // Runs one step of the open challenge, then reads the challenge and the race again. They are read
  // after a refusal too, because the usual reason is that the race has changed in the meantime.
  private async solve(command: () => Promise<void>, fallback: string): Promise<void> {
    this.pending.set(true);
    this.challengeError.set(null);
    this.challengeSuccess.set(null);
    try {
      await command();
    } catch (failure) {
      this.challengeError.set(serverMessage(failure, fallback));
    } finally {
      this.pending.set(false);
      this.reloadChallenge();
      this.race.reload();
    }
  }

  // Every report first sends the explorer's current position again, so the server sees a fresh one
  // even when the explorer has not moved. A refused report is repeated with the next one.
  private async report(): Promise<void> {
    const opened = this.opened();
    if (
      opened?.type !== 'SocialChallenge' ||
      this.lastExecution()?.status !== 'Active' ||
      !this.lastRace()?.isCompeting
    ) {
      return;
    }

    const position = this.position();
    let refusal: string | null = null;
    try {
      if (position !== null) {
        await this.racing.setPosition(position);
      }
      await this.racing.reportPosition(opened.id, this.id());
    } catch (failure) {
      refusal = serverMessage(failure, 'Could not report your position.');
    }
    // The explorer may have gone back to the list, or to another challenge, in the meantime.
    if (this.opened() === opened) {
      this.challengeError.set(refusal);
      this.execution.reload();
    }
    this.race.reload();
  }

  protected askToLeave(): void {
    this.leaveError.set(null);
    this.confirmingLeave.set(true);
    focusElement('leave-warning');
  }

  protected cancelLeave(): void {
    this.confirmingLeave.set(false);
    focusElement('leave');
  }

  protected async leave(): Promise<void> {
    this.pending.set(true);
    this.leaveError.set(null);
    try {
      await this.racing.abandon(this.id());
      await this.router.navigate(['/games']);
    } catch (failure) {
      this.leaveError.set(serverMessage(failure, 'Could not leave the competition.'));
      this.confirmingLeave.set(false);
      this.race.reload();
    } finally {
      this.pending.set(false);
    }
  }
}
