import { Component, effect, input, output, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import {
  AssessmentReasonKind,
  AssessmentResultDto,
  PackingItemDto,
  PackingItemKind,
  PackingReasonKind,
  SlotRating,
  TransportMode,
  TransportTimeDto,
  VisitSlotInputDto,
  WeatherState,
} from '../../api/exploration-api-types';

// A tourist chooses a day, a departure and a transport mode, and sees how suitable the weather is
// and what to bring.
// The page of a tour has this section before and after the purchase; the page asks the server.
@Component({
  imports: [FormField],
  selector: 'app-slot-assessment',
  styleUrl: './slot-assessment.scss',
  templateUrl: './slot-assessment.html',
})
export class SlotAssessment {
  readonly transportTimes = input.required<TransportTimeDto[]>();
  // null until the server answers for the chosen slot.
  readonly result = input.required<AssessmentResultDto | null>();
  readonly loading = input(false);
  readonly failed = input(false);

  // null while the day, the departure or the transport mode is not chosen.
  readonly slotChange = output<VisitSlotInputDto | null>();
  readonly retry = output();

  protected readonly form = form(
    signal<{ day: string; hour: string; transport: TransportMode | '' }>({
      day: '',
      hour: '',
      transport: '',
    }),
  );

  // "00:00" to "23:00". Only the server knows the time at the tour's place, so every hour is offered.
  protected readonly hours = Array.from(
    { length: 24 },
    (_, hour) => `${String(hour).padStart(2, '0')}:00`,
  );

  protected readonly ratingLabels: Record<SlotRating, string> = {
    Favourable: 'Favourable',
    ConditionallyFavourable: 'Conditionally favourable',
    Unfavourable: 'Unfavourable',
  };

  protected readonly reasonLabels: Record<AssessmentReasonKind, string> = {
    Thunderstorm: 'Thunderstorm',
    FreezingRain: 'Freezing rain',
    HeavyPrecipitation: 'Heavy precipitation',
    StrongWind: 'Strong wind',
    ExtremeHeat: 'Extreme heat',
    ExtremeCold: 'Extreme cold',
    Precipitation: 'Precipitation',
    Wind: 'Wind',
    Heat: 'Heat',
    Cold: 'Cold',
    Fog: 'Fog',
    Snow: 'Snow',
    UnknownWeather: 'Unknown weather',
  };

  protected readonly packingItemLabels: Record<PackingItemKind, string> = {
    Raincoat: 'Raincoat',
    Umbrella: 'Umbrella',
    WaterproofShoes: 'Waterproof shoes',
    Water: 'Water',
    SunProtection: 'Sun protection',
    WarmJacket: 'Warm jacket',
    Gloves: 'Gloves',
  };

  // Lower case, because the reasons follow the item's name in the same row.
  protected readonly packingReasonLabels: Record<PackingReasonKind, string> = {
    Thunderstorm: 'thunderstorm',
    Rain: 'rain',
    Wind: 'wind',
    Snow: 'snow',
    Heat: 'heat',
    Cold: 'cold',
    LongTour: 'long tour',
    HardTour: 'hard tour',
    WalkingTour: 'walking tour',
    BicycleTour: 'bicycle tour',
  };

  protected readonly stateLabels: Record<WeatherState, string> = {
    Clear: 'Clear',
    PartlyCloudy: 'Partly cloudy',
    Overcast: 'Overcast',
    Fog: 'Fog',
    Drizzle: 'Drizzle',
    Rain: 'Rain',
    FreezingRain: 'Freezing rain',
    Snow: 'Snow',
    Thunderstorm: 'Thunderstorm',
    Unknown: 'Unknown',
  };

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the form once: the only transport mode is already chosen.
      const times = this.transportTimes();
      if (!this.prefilled) {
        this.prefilled = true;
        if (times.length === 1) {
          this.form.transport().value.set(times[0].transport);
        }
      }
    });
  }

  // A half-typed day keeps the previous one in the form but makes the form invalid.
  protected changeSlot(): void {
    const day = this.form.day().value();
    const hour = this.form.hour().value();
    const transport = this.form.transport().value();
    if (!this.form().valid() || day === '' || hour === '' || transport === '') {
      this.slotChange.emit(null);
      return;
    }
    // The departure is the local time at the tour's place, so it is sent as text, without a zone.
    this.slotChange.emit({ transport, departure: `${day}T${hour}:00` });
  }

  // "2026-12-31T14:00:00" is the local time at the tour's place, so its "14:00" is shown as it is,
  // without a conversion to the browser's zone.
  protected localHour(time: string): string {
    return time.slice(11, 16);
  }

  // "rain from 10:00 to 11:00, bicycle tour": only a reason from the weather has a period.
  protected packingReasons(item: PackingItemDto): string {
    return item.reasons
      .map((reason) => {
        const label = this.packingReasonLabels[reason.kind];
        return reason.from === null || reason.to === null
          ? label
          : `${label} from ${this.localHour(reason.from)} to ${this.localHour(reason.to)}`;
      })
      .join(', ');
  }

  protected decimal(value: number): string {
    return value.toFixed(1);
  }

  // The refresh time is in UTC and is shown in the user's own time: "10 Dec 2026, 18:42".
  protected when(iso: string): string {
    return new Date(iso).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
  }
}
