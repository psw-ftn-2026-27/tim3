import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, min, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Analytics } from '../../../../shared/analytics/analytics';
import {
  LocationMap,
  MapCircle,
  MapLocation,
} from '../../../../shared/map/location-map/location-map';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  AudioGuideDto,
  AudioGuideKeyPointDto,
  TourDto,
  TourKeyPointsDto,
  TransportMode,
} from '../../api/exploration-api-types';
import { TourAuthoring } from '../tour-authoring';

// Where the author manages a tour: its key points, transport times, free trial and audio guide,
// archiving it and publishing it again. A draft is edited on the tour editor's page.
@Component({
  imports: [FormField, LocationMap, RouterLink],
  selector: 'app-key-points',
  styleUrl: './key-points.scss',
  templateUrl: './key-points.html',
})
export class KeyPoints {
  private readonly tourAuthoring = inject(TourAuthoring);
  private readonly analytics = inject(Analytics);

  readonly id = input.required<string>();

  protected readonly tour = httpResource<TourKeyPointsDto>(
    () => `/api/exploration/tours/${this.id()}/key-points`,
  );

  protected readonly tourErrorStatus = computed(() => {
    const failure = this.tour.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The key points come without the transport times, so those are read from the author's tours.
  private readonly myTours = httpResource<TourDto[]>(() => '/api/exploration/tours/mine');
  protected readonly transportTimes = computed(() =>
    this.myTours.hasValue()
      ? (this.myTours.value().find((tour) => tour.id === this.id())?.transportTimes ?? null)
      : null,
  );
  // The server takes one time for each transport.
  protected readonly missingModes = computed(() =>
    TRANSPORT_MODES.filter(
      (mode) => !(this.transportTimes() ?? []).some((time) => time.transport === mode),
    ),
  );

  // At most one of the two is open: the question before archiving, or the form of a new time.
  protected readonly panel = signal<'archive' | 'transport' | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);

  protected readonly timeForm = form(
    signal({ transport: 'Walking' as TransportMode, minutes: null as number | null }),
    (path) => {
      required(path.minutes, { message: 'Minutes are required.' });
      min(path.minutes, 1, { message: 'Minutes must be at least 1.' });
    },
  );

  protected readonly locations = computed<MapLocation[]>(() =>
    (this.tour.value()?.keyPoints ?? []).map((point) => point.location),
  );

  protected readonly lengthText = computed(() => {
    const length = this.tour.value()?.length;
    if (length === undefined) {
      return '';
    }
    return `${length.isStraightLine ? 'about ' : ''}${length.kilometres.toFixed(2)} km`;
  });

  // A trial can be turned on only for a published tour that costs more than 0 EC.
  protected readonly trialAvailable = computed(() => {
    const current = this.tour.value();
    return current?.status === 'Published' && (current.priceInEc ?? 0) > 0;
  });

  // The counts the author may choose: from 1 to 3, and fewer than the tour's key points,
  // so the tour cannot be finished on the trial.
  protected readonly allowedFreeKeyPoints = computed(() => {
    const total = this.tour.value()?.keyPoints.length ?? 0;
    const counts: number[] = [];
    for (let count = 1; count <= Math.min(MAX_FREE_KEY_POINTS, total - 1); count++) {
      counts.push(count);
    }
    return counts;
  });

  // A select gives its value as text, so the model holds the chosen count as text.
  protected readonly trialForm = form(signal({ freeKeyPoints: '1' }));

  protected readonly trialFormOpen = signal(false);
  protected readonly trialPending = signal(false);
  protected readonly trialError = signal<string | null>(null);
  protected readonly trialSuccess = signal<string | null>(null);

  // The saved trial as text, or null while the trial is off.
  protected readonly savedTrialText = computed(() => {
    const saved = this.tour.value()?.freeKeyPoints ?? null;
    return saved === null ? null : freeKeyPointsText(saved);
  });

  // While the trial form is open, the list and the map show the author's choice before it is
  // saved; otherwise they show the saved trial. Null while there is no trial to show.
  protected readonly freeKeyPoints = computed(() => {
    if (!this.trialAvailable()) {
      return null;
    }
    if (this.trialFormOpen()) {
      return Number(this.trialForm.freeKeyPoints().value());
    }
    return this.tour.value()?.freeKeyPoints ?? null;
  });

  // The trial's border: the circle around the first locked key point, within which a visitor
  // would reach it.
  protected readonly trialCircle = computed<MapCircle | null>(() => {
    const free = this.freeKeyPoints();
    const firstLocked = free === null ? undefined : this.tour.value()?.keyPoints[free];
    return firstLocked === undefined
      ? null
      : { center: firstLocked.location, radiusInMetres: KEY_POINT_REACH_IN_METRES };
  });

  // The server measures the distance from every key point to the next one; the page picks
  // the one from the last free key point.
  protected readonly distanceText = computed(() => {
    const free = this.freeKeyPoints();
    const lastFree = free === null ? undefined : this.tour.value()?.keyPoints[free - 1];
    const metres = lastFree?.distanceToNextInMetres ?? null;
    return metres === null ? null : `${Math.round(metres)} m`;
  });

  protected openArchive(): void {
    this.clearMessages();
    this.panel.set('archive');
    focusElement('panel-title');
  }

  protected openTransport(): void {
    this.clearMessages();
    this.timeForm().reset({ transport: this.missingModes()[0], minutes: null });
    this.panel.set('transport');
    focusElement('minutes');
  }

  protected async archive(): Promise<void> {
    await this.run(() => this.tourAuthoring.archive(this.id()), 'Tour archived.');
  }

  protected async reactivate(): Promise<void> {
    await this.run(async () => {
      await this.tourAuthoring.reactivate(this.id());
      this.analytics.record('tour_published', { tour_id: this.id(), publication: 'repeated' });
    }, 'Tour is published again.');
  }

  protected async addTransportTime(event: Event): Promise<void> {
    event.preventDefault();
    const minutes = this.timeForm.minutes().value();
    if (minutes === null || !this.timeForm().valid()) {
      return;
    }
    const transport = this.timeForm.transport().value();
    // The new time appears in the section itself, so no success message is needed.
    await this.run(
      () => this.tourAuthoring.addTransportTime(this.id(), { transport, minutes }),
      null,
    );
  }

  private async run(command: () => Promise<void>, done: string | null): Promise<void> {
    if (this.pending()) {
      return;
    }
    this.pending.set(true);
    this.clearMessages();
    try {
      await command();
      this.panel.set(null);
      this.success.set(done);
      this.tour.reload();
      this.myTours.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Something went wrong. Try again.'));
    } finally {
      this.pending.set(false);
    }
  }

  private clearMessages(): void {
    this.error.set(null);
    this.success.set(null);
  }

  // Opens the trial form with the saved count, or with 1 while the trial is off.
  protected openTrialForm(): void {
    this.clearTrialMessages();
    this.trialForm().reset({ freeKeyPoints: String(this.tour.value()?.freeKeyPoints ?? 1) });
    this.trialFormOpen.set(true);
  }

  // A failed save keeps the form open with the chosen count, so the author can save again.
  protected async saveTrial(event: Event): Promise<void> {
    event.preventDefault();
    if (this.trialPending()) {
      return;
    }
    const freeKeyPoints = Number(this.trialForm.freeKeyPoints().value());
    this.trialPending.set(true);
    this.clearTrialMessages();
    try {
      await this.tourAuthoring.offerTrial(this.id(), { freeKeyPoints });
      this.trialFormOpen.set(false);
      this.tour.reload();
      this.trialSuccess.set(`Trial saved: ${freeKeyPointsText(freeKeyPoints)}.`);
    } catch (failure) {
      this.trialError.set(serverMessage(failure, 'Could not save the trial.'));
    } finally {
      this.trialPending.set(false);
    }
  }

  // The section itself then says that the trial is off, so no success message is needed.
  protected async withdrawTrial(): Promise<void> {
    this.trialPending.set(true);
    this.clearTrialMessages();
    try {
      await this.tourAuthoring.withdrawTrial(this.id());
      this.trialFormOpen.set(false);
      this.tour.reload();
    } catch (failure) {
      this.trialError.set(serverMessage(failure, 'Could not turn off the trial.'));
    } finally {
      this.trialPending.set(false);
    }
  }

  // The next trial command, or opening the trial form, clears the previous trial messages.
  private clearTrialMessages(): void {
    this.trialError.set(null);
    this.trialSuccess.set(null);
  }

  // The audio guide: a recording for each key point, published once every key point has one.
  protected readonly audioGuide = httpResource<AudioGuideDto>(
    () => `/api/exploration/tours/${this.id()}/audio-guide`,
  );

  protected readonly audioGuideErrorStatus = computed(() => {
    const failure = this.audioGuide.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The guide can be published once, when every key point has a recording.
  protected readonly audioGuideReady = computed(() => {
    const guide = this.audioGuide.value();
    return (
      guide !== undefined &&
      !guide.isPublished &&
      guide.keyPoints.length > 0 &&
      guide.keyPoints.every((point) => point.recording !== null)
    );
  });

  protected readonly recordingForm = form(signal({ audioAddress: '', transcript: '' }), (path) => {
    required(path.audioAddress, { message: 'Audio address is required.' });
    required(path.transcript, { message: 'Transcript is required.' });
  });

  // The key point whose recording form is open below it; null while the form is closed.
  protected readonly recordingKeyPointId = signal<string | null>(null);
  protected readonly audioPending = signal(false);
  protected readonly audioError = signal<string | null>(null);
  protected readonly audioSuccess = signal<string | null>(null);

  // Opens the form below the key point, filled with its recording when it has one.
  protected openRecordingForm(point: AudioGuideKeyPointDto): void {
    this.clearAudioMessages();
    this.recordingForm().reset({
      audioAddress: point.recording?.audioAddress ?? '',
      transcript: point.recording?.transcript ?? '',
    });
    this.recordingKeyPointId.set(point.id);
    focusElement('audio-address');
  }

  // A failed save keeps the form open with what the author typed, so they can save again.
  protected async saveRecording(event: Event): Promise<void> {
    event.preventDefault();
    const keyPointId = this.recordingKeyPointId();
    if (keyPointId === null || this.audioPending()) {
      return;
    }
    if (!this.recordingForm().valid()) {
      this.recordingForm().markAsTouched();
      focusElement(this.recordingForm.audioAddress().valid() ? 'transcript' : 'audio-address');
      return;
    }
    const dto = {
      audioAddress: this.recordingForm.audioAddress().value(),
      transcript: this.recordingForm.transcript().value(),
    };
    await this.runAudio(
      () => this.tourAuthoring.recordKeyPoint(this.id(), keyPointId, dto),
      'Recording saved.',
      'Could not save the recording.',
    );
  }

  protected async removeRecording(keyPointId: string): Promise<void> {
    await this.runAudio(
      () => this.tourAuthoring.removeRecording(this.id(), keyPointId),
      'Recording deleted.',
      'Could not delete the recording.',
    );
  }

  protected async publishAudioGuide(): Promise<void> {
    await this.runAudio(
      () => this.tourAuthoring.publishAudioGuide(this.id()),
      'Audio guide published.',
      'Could not publish the audio guide.',
    );
  }

  private async runAudio(
    command: () => Promise<void>,
    done: string,
    fallback: string,
  ): Promise<void> {
    if (this.audioPending()) {
      return;
    }
    this.audioPending.set(true);
    this.clearAudioMessages();
    try {
      await command();
      this.recordingKeyPointId.set(null);
      this.audioSuccess.set(done);
      this.audioGuide.reload();
    } catch (failure) {
      this.audioError.set(serverMessage(failure, fallback));
    } finally {
      this.audioPending.set(false);
    }
  }

  // The next audio command, or opening the recording form, clears the previous audio messages.
  private clearAudioMessages(): void {
    this.audioError.set(null);
    this.audioSuccess.set(null);
  }
}

// A key point is reached within 50 metres, so the circle shows where the trial ends.
const KEY_POINT_REACH_IN_METRES = 50;

const TRANSPORT_MODES: TransportMode[] = ['Walking', 'Bicycle', 'Car'];

const MAX_FREE_KEY_POINTS = 3;

function freeKeyPointsText(count: number): string {
  return count === 1 ? '1 free key point' : `${count} free key points`;
}
