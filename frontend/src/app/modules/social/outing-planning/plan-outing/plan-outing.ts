import { Component, inject, input, signal } from '@angular/core';
import { FormField, form, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { ScheduleOutingDto } from '../../api/social-api-types';
import { OutingPlanning } from '../outing-planning';
import { ParcelCard, ParcelValue } from '../parcel-card/parcel-card';

const DAY_IN_MS = 24 * 60 * 60 * 1000;

// The departure is from 3 to 7 days after today. Offering only those days is display;
// the server checks the rule by Serbian time.
const FIRST_DEPARTURE_DAY = 3;
const LAST_DEPARTURE_DAY = 7;

@Component({
  imports: [FormField, ParcelCard, RouterLink],
  selector: 'app-plan-outing',
  styleUrl: './plan-outing.scss',
  templateUrl: './plan-outing.html',
})
export class PlanOuting {
  private readonly outingPlanning = inject(OutingPlanning);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  // Today in Serbia, because the server counts the parcel days from its own today.
  private readonly today = serbianToday();

  protected readonly departureDays: { date: string; label: string }[] = [];

  // The parcels list keeps every parcel typed so far. Only the first ones, one per day until
  // the departure, are shown and sent, so a parcel hidden by an earlier date comes back.
  protected readonly form = form(
    signal({
      title: '',
      departureDate: '',
      meetingPlace: '',
      gatheringTime: '',
      whatToBring: '',
      destination: '',
      parcels: [] as ParcelValue[],
    }),
    (path) => {
      required(path.title, { message: 'Title is required.' });
      required(path.departureDate, { message: 'Departure date is required.' });
      required(path.meetingPlace, { message: 'Meeting place is required.' });
      required(path.gatheringTime, { message: 'Gathering time is required.' });
      required(path.whatToBring, { message: 'What to bring is required.' });
      required(path.destination, { message: 'Destination is required.' });
      validate(path.parcels, ({ value, valueOf }) => {
        const shown = value().slice(0, this.dayCount(valueOf(path.departureDate)));
        const incomplete = shown.some(
          (parcel) => parcel.text.trim() === '' || filledAnswers(parcel).length === 0,
        );
        return incomplete
          ? {
              kind: 'parcels',
              message: 'Every parcel needs a puzzle text and at least one accepted answer.',
            }
          : null;
      });
    },
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  constructor() {
    for (let day = FIRST_DEPARTURE_DAY; day <= LAST_DEPARTURE_DAY; day++) {
      const date = addDays(this.today, day);
      this.departureDays.push({ date, label: dayLabel(date) });
    }
  }

  // One parcel for each day from today up to the day before the departure.
  protected dayCount(departureDate: string): number {
    if (departureDate === '') {
      return 0;
    }
    return Math.round((Date.parse(departureDate) - Date.parse(this.today)) / DAY_IN_MS);
  }

  // "Day 1, Mon 28 Dec"
  protected parcelLabel(index: number): string {
    return `Day ${index + 1}, ${dayLabel(addDays(this.today, index))}`;
  }

  // A later date adds empty parcels at the end; an earlier one keeps the extra parcels hidden.
  protected addMissingParcels(): void {
    const count = this.dayCount(this.form.departureDate().value());
    this.form.parcels().value.update((parcels) => {
      const added = [...parcels];
      while (added.length < count) {
        added.push({ kind: 'Question', text: '', answers: [''] });
      }
      return added;
    });
  }

  protected addAnswer(parcelIndex: number): void {
    this.form.parcels[parcelIndex].answers().value.update((answers) => [...answers, '']);
  }

  protected removeAnswer(parcelIndex: number, answerIndex: number): void {
    this.form.parcels[parcelIndex]
      .answers()
      .value.update((answers) => answers.filter((_, i) => i !== answerIndex));
  }

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    const value = this.form().value();
    const dto: ScheduleOutingDto = {
      title: value.title,
      departureDate: value.departureDate,
      meetingPlace: value.meetingPlace,
      // The time field gives hours and minutes; the server reads seconds as well.
      gatheringTime: value.gatheringTime === '' ? null : `${value.gatheringTime}:00`,
      whatToBring: value.whatToBring,
      destination: value.destination,
      parcels: value.parcels.slice(0, this.dayCount(value.departureDate)).map((parcel, index) => ({
        day: addDays(this.today, index),
        kind: parcel.kind,
        text: parcel.text,
        acceptedAnswers: filledAnswers(parcel),
      })),
    };

    this.pending.set(true);
    this.error.set(null);
    try {
      await this.outingPlanning.schedule(this.id(), dto);
      await this.router.navigate(['/social/clubs', this.id()]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not schedule the outing.'));
    } finally {
      this.pending.set(false);
    }
  }
}

// An answer field left empty is not one of the accepted answers.
function filledAnswers(parcel: ParcelValue): string[] {
  return parcel.answers.filter((answer) => answer.trim() !== '');
}

// "2026-12-28"
function serbianToday(): string {
  return new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/Belgrade' }).format(new Date());
}

// Dates are "2026-12-28" strings, read as midnight UTC, so adding days never crosses a time zone.
function addDays(date: string, days: number): string {
  const result = new Date(date);
  result.setUTCDate(result.getUTCDate() + days);
  return result.toISOString().slice(0, 10);
}

// "Mon 28 Dec"
function dayLabel(date: string): string {
  return new Date(date).toLocaleDateString('en-GB', {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
    timeZone: 'UTC',
  });
}
