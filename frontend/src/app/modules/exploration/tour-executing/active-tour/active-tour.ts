import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, DestroyRef, computed, effect, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Analytics } from '../../../../shared/analytics/analytics';
import { UserPositionDto } from '../../../../shared/api/maps';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ActiveTourDto,
  ReachedKeyPointDto,
  TourExecutionDto,
} from '../../api/exploration-api-types';
import { AudioMode } from '../audio-mode/audio-mode';
import { TourExecuting } from '../tour-executing';

const CHECK_INTERVAL_MS = 10_000;
const HOLD_TO_EXIT_MS = 2_000;

@Component({
  imports: [AudioMode, LocationMap, RouterLink],
  selector: 'app-active-tour',
  styleUrl: './active-tour.scss',
  templateUrl: './active-tour.html',
})
export class ActiveTour {
  private readonly tourExecuting = inject(TourExecuting);
  private readonly router = inject(Router);
  private readonly analytics = inject(Analytics);

  protected readonly activeTour = httpResource<ActiveTourDto>(
    () => '/api/exploration/tour-executions/active',
  );
  protected readonly activeTourErrorStatus = computed(() => {
    const failure = this.activeTour.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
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
  // Only 404 means that the explorer has not set a position yet.
  protected readonly positionMissing = computed(() => {
    const failure = this.userPosition.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });
  protected readonly positionError = signal<string | null>(null);

  // The street route runs from the position to the next key point, so it needs both.
  protected readonly locations = computed<MapLocation[]>(() => {
    const position = this.position();
    const nextKeyPoint = this.activeTour.value()?.nextKeyPoint ?? null;
    if (nextKeyPoint === null) {
      return [];
    }
    if (position === null) {
      return [nextKeyPoint.location];
    }
    return [position, nextKeyPoint.location];
  });

  // How far the next key point is in a straight line; null while either end is unknown.
  protected readonly distanceText = computed(() => {
    const position = this.position();
    const nextKeyPoint = this.activeTour.value()?.nextKeyPoint ?? null;
    if (position === null || nextKeyPoint === null) {
      return null;
    }
    const metres = distanceInMetres(position, nextKeyPoint.location);
    return metres < 1000 ? `${Math.round(metres)} m` : `${(metres / 1000).toFixed(1)} km`;
  });

  // What the page knew about the active tour just before the last check. The execution id
  // outlives the active tour, so the page knows where to go once the tour is over. The tour id
  // is kept because the execution read afterwards does not carry it.
  private readonly executionId = signal<string | null>(null);
  private readonly tourId = signal<string | null>(null);
  private readonly reachedCount = signal<number | null>(null);

  // A key point reached by the last check: the reloaded tour has more reached points than before.
  protected readonly reachedMessage = computed(() => {
    const known = this.reachedCount();
    if (known === null || !this.activeTour.hasValue()) {
      return null;
    }
    const reached = this.activeTour.value().reachedKeyPoints;
    if (reached.length <= known) {
      return null;
    }
    return `You reached ${reached[reached.length - 1].name}.`;
  });

  // The execution of a tour that is no longer active; null while the tour is active. While the
  // explorer leaves the tour with "Leave tour", abandon() decides where to go, so it stays null.
  protected readonly endedExecutionId = computed(() =>
    this.activeTourErrorStatus() === 404 && !this.abandonPending() ? this.executionId() : null,
  );
  // Read once the tour is over, because only its status tells a completed tour from an abandoned one.
  private readonly endedExecution = httpResource<TourExecutionDto>(() => {
    const executionId = this.endedExecutionId();
    return executionId === null
      ? undefined
      : '/api/exploration/tour-executions/' + encodeURIComponent(executionId);
  });
  // The effect below can run more than once, but the end of a tour is handled only once.
  private endHandled = false;

  protected readonly checkError = signal<string | null>(null);

  // "Leave tour" first asks for confirmation in its place.
  protected readonly confirmingLeave = signal(false);
  protected readonly abandonPending = signal(false);
  protected readonly abandonError = signal<string | null>(null);

  // The audio mode is open while it shows a reached key point; null while it is closed. One
  // plain audio element of the browser plays every recording. It is not on the page, so the
  // page keeps it here and passes only its state to the audio mode.
  protected readonly audioKeyPoint = signal<ReachedKeyPointDto | null>(null);
  protected readonly audioPlaying = signal(false);
  protected readonly autoplayBlocked = signal(false);
  protected readonly audioError = signal<string | null>(null);
  // Where the recording is and how long it is, in seconds; 0 until the browser knows.
  protected readonly audioTime = signal(0);
  protected readonly audioDuration = signal(0);
  protected readonly holdingExit = signal(false);
  private readonly audio = new Audio();
  // Reached key points whose recording waits until the current one finishes.
  private readonly waitingRecordings: ReachedKeyPointDto[] = [];
  // The current recording ended or could not load, so a newly reached one may start at once.
  private recordingFinished = false;
  // How many reached key points the page has already looked at for a recording.
  private audioCheckedCount = 0;
  private holdTimer: ReturnType<typeof setTimeout> | undefined;
  // The execution of a tour that ended while the audio mode was open; the page moves to it once
  // the explorer leaves the audio mode.
  private leaveAfterAudio: string | null = null;

  // Every 10 seconds the page asks the server whether the explorer has reached the next key
  // point, then reads the active tour again. The timer stops when the explorer leaves the page.
  constructor() {
    // The checks keep running in the audio mode, so key points are reached while it is open.
    // Leaving the page also stops the recording and the hold on "Hold to exit".
    const timer = setInterval(() => void this.check(), CHECK_INTERVAL_MS);
    inject(DestroyRef).onDestroy(() => {
      clearInterval(timer);
      clearTimeout(this.holdTimer);
      this.audio.pause();
    });

    this.audio.addEventListener('play', () => {
      this.recordingFinished = false;
      this.audioPlaying.set(true);
    });
    this.audio.addEventListener('pause', () => this.audioPlaying.set(false));
    this.audio.addEventListener('timeupdate', () => this.audioTime.set(this.audio.currentTime));
    // A stream of unknown length reports an infinite duration; the bar then stays empty.
    this.audio.addEventListener('durationchange', () =>
      this.audioDuration.set(Number.isFinite(this.audio.duration) ? this.audio.duration : 0),
    );
    this.audio.addEventListener('ended', () => this.finishRecording(true));
    this.audio.addEventListener('error', () => {
      if (this.audioKeyPoint() === null) {
        return;
      }
      this.audioError.set('Could not load the recording. Its text is above.');
      this.finishRecording(false);
    });

    // A check that reaches a key point with a recording opens the audio mode. The reached
    // points arrive in the reloaded resource, not from the command, so effect() starts the
    // recording from them. The count makes sure that each reached point is looked at once.
    effect(() => {
      const known = this.reachedCount();
      if (known === null || !this.activeTour.hasValue()) {
        return;
      }
      const reached = this.activeTour.value().reachedKeyPoints;
      const from = Math.max(known, this.audioCheckedCount);
      this.audioCheckedCount = Math.max(this.audioCheckedCount, reached.length);
      for (const point of reached.slice(from)) {
        if (point.recording !== null) {
          this.queueRecording(point);
        }
      }
    });

    // When the active tour is gone (the last key point was reached, or the tour was abandoned
    // in another tab), the page reads that execution, records a completed tour and moves to the
    // execution's page. When the read fails, it only moves. The answers arrive in the resources,
    // not from the command, so effect() drives the router from them. A completed tour first
    // plays the recording of its last key point: the page then moves only once the explorer
    // leaves the audio mode.
    effect(() => {
      const executionId = this.endedExecutionId();
      const tourId = this.tourId();
      const completed =
        this.endedExecution.hasValue() && this.endedExecution.value().status === 'Completed';
      const answered = this.endedExecution.hasValue() || this.endedExecution.error() !== undefined;
      if (executionId === null || !answered || this.endHandled) {
        return;
      }
      this.endHandled = true;
      if (completed && tourId !== null) {
        this.analytics.record('tour_completed', { tour_id: tourId });
      }
      if (completed) {
        // Only the points the last check reached are new; earlier ones were already heard.
        const reached = this.endedExecution.value().reachedKeyPoints;
        const from = Math.max(this.reachedCount() ?? reached.length, this.audioCheckedCount);
        for (const point of reached.slice(from)) {
          if (point.recording !== null) {
            this.queueRecording(point);
          }
        }
        this.audioCheckedCount = reached.length;
      }
      if (completed && this.audioKeyPoint() !== null) {
        this.leaveAfterAudio = executionId;
        return;
      }
      void this.router.navigate(['/exploration/executions', executionId]);
    });
  }

  // The pin moves only after the server saves the position and the page reads it again.
  protected async setPosition(position: MapLocation): Promise<void> {
    this.positionError.set(null);
    try {
      await this.tourExecuting.setPosition(position);
      this.userPosition.reload();
    } catch (failure) {
      this.positionError.set(serverMessage(failure, 'Could not save your position.'));
    }
  }

  // The question and the button replace each other, so the focus moves to the new one after the
  // next render.
  protected askToLeave(): void {
    this.abandonError.set(null);
    this.confirmingLeave.set(true);
    requestAnimationFrame(() => document.getElementById('leave-question')?.focus());
  }

  protected stayOnTour(): void {
    this.confirmingLeave.set(false);
    requestAnimationFrame(() => document.getElementById('leave-tour')?.focus());
  }

  // A tourist on a trial has no purchased tour page, so they return to the public tour page.
  protected async abandon(active: ActiveTourDto): Promise<void> {
    this.abandonPending.set(true);
    this.abandonError.set(null);
    try {
      await this.tourExecuting.abandon();
      if (active.isPurchased) {
        await this.router.navigate(['/exploration/purchased', active.tourId]);
      } else {
        await this.router.navigate(['/exploration/tours', active.tourId]);
      }
    } catch (failure) {
      this.abandonError.set(serverMessage(failure, 'Could not leave the tour.'));
      this.activeTour.reload();
    } finally {
      this.abandonPending.set(false);
    }
  }

  protected togglePlay(): void {
    if (this.audio.paused) {
      this.autoplayBlocked.set(false);
      void this.startPlaying();
    } else {
      this.audio.pause();
    }
  }

  // The recording moves by ten seconds, but never before its start or past its end. Until the
  // browser knows how long the recording is, there is nothing to move.
  protected skip(seconds: number): void {
    const duration = this.audio.duration;
    if (!Number.isFinite(duration)) {
      return;
    }
    this.audio.currentTime = Math.min(Math.max(this.audio.currentTime + seconds, 0), duration);
  }

  protected restart(): void {
    this.audio.currentTime = 0;
    void this.startPlaying();
  }

  // A single tap does not leave the audio mode: the explorer has to hold the button for two
  // seconds, and letting go earlier cancels it. A held key repeats, so a hold starts only once.
  protected startExitHold(): void {
    if (this.holdingExit()) {
      return;
    }
    this.holdingExit.set(true);
    this.holdTimer = setTimeout(() => this.closeAudioMode(), HOLD_TO_EXIT_MS);
  }

  protected stopExitHold(): void {
    clearTimeout(this.holdTimer);
    this.holdingExit.set(false);
  }

  protected reachedAt(iso: string): string {
    return new Date(iso).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
  }

  // Only a page that shows an active tour checks; while the explorer abandons it, there is
  // nothing left to check. A 404 means the tour is no longer active, which the reload shows.
  private async check(): Promise<void> {
    if (!this.activeTour.hasValue() || this.abandonPending()) {
      return;
    }
    const active = this.activeTour.value();
    this.executionId.set(active.executionId);
    this.tourId.set(active.tourId);
    this.reachedCount.set(active.reachedKeyPoints.length);
    try {
      await this.tourExecuting.check();
      this.checkError.set(null);
    } catch (failure) {
      if (!(failure instanceof HttpErrorResponse && failure.status === 404)) {
        this.checkError.set(serverMessage(failure, 'Could not check your position.'));
      }
    } finally {
      this.activeTour.reload();
    }
  }

  // A newly reached key point's recording starts at once when the audio mode is closed or the
  // current recording has finished; otherwise it waits until the current one finishes.
  private queueRecording(point: ReachedKeyPointDto): void {
    if (this.audioKeyPoint() === null || this.recordingFinished) {
      this.playRecording(point);
    } else {
      this.waitingRecordings.push(point);
    }
  }

  // The next waiting recording, if any, starts. Otherwise a recording that played to the end
  // closes the audio mode, so the explorer is back on the active tour, and one that could not
  // load leaves it open, so its text can still be read.
  private finishRecording(playedToTheEnd: boolean): void {
    const next = this.waitingRecordings.shift();
    if (next !== undefined) {
      this.playRecording(next);
      return;
    }
    if (playedToTheEnd) {
      this.closeAudioMode();
      return;
    }
    this.recordingFinished = true;
  }

  // The audio mode replaces the page, so the focus moves to its heading when it opens.
  private playRecording(point: ReachedKeyPointDto): void {
    if (point.recording === null) {
      return;
    }
    const opening = this.audioKeyPoint() === null;
    this.audioKeyPoint.set(point);
    this.recordingFinished = false;
    this.autoplayBlocked.set(false);
    this.audioError.set(null);
    this.audioTime.set(0);
    this.audioDuration.set(0);
    this.audio.src = point.recording.audioAddress;
    void this.startPlaying();
    if (opening) {
      focusElement('audio-mode-title');
    }
  }

  // The browser may refuse to start a recording the explorer did not start with a tap; then the
  // audio mode shows a big play button instead. A recording that cannot load is reported by the
  // audio element's error event.
  private async startPlaying(): Promise<void> {
    try {
      await this.audio.play();
    } catch (failure) {
      if (failure instanceof DOMException && failure.name === 'NotAllowedError') {
        this.autoplayBlocked.set(true);
      }
    }
  }

  // The explorer held "Hold to exit" or the last recording ended. Recordings still waiting are
  // dropped: the explorer chose to leave the audio mode.
  private closeAudioMode(): void {
    clearTimeout(this.holdTimer);
    this.holdingExit.set(false);
    this.waitingRecordings.length = 0;
    this.audio.pause();
    this.audioKeyPoint.set(null);
    this.autoplayBlocked.set(false);
    this.audioError.set(null);
    if (this.leaveAfterAudio !== null) {
      void this.router.navigate(['/exploration/executions', this.leaveAfterAudio]);
    }
  }
}

// The haversine formula: the distance between two points on a sphere the size of the Earth.
function distanceInMetres(from: MapLocation, to: MapLocation): number {
  const radians = (degrees: number) => (degrees * Math.PI) / 180;
  const latitudeHalf = Math.sin(radians(to.latitude - from.latitude) / 2);
  const longitudeHalf = Math.sin(radians(to.longitude - from.longitude) / 2);
  const a =
    latitudeHalf ** 2 +
    Math.cos(radians(from.latitude)) * Math.cos(radians(to.latitude)) * longitudeHalf ** 2;
  return 2 * 6_371_000 * Math.asin(Math.sqrt(a));
}
