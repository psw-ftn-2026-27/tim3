import { Component, computed, effect, input, output, signal } from '@angular/core';
import { FormField, form, maxLength, min, required, validate } from '@angular/forms/signals';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { focusElement } from '../../../../shared/util/focus-element';
import { CompetitionDto, CompetitionType, CreateCompetitionDto } from '../../api/games-api-types';

// An emptied number field holds null, which the required validator reports.
function wholeNumber(value: number | null) {
  return value === null || Number.isInteger(value)
    ? null
    : { kind: 'integer', message: 'Enter a whole number.' };
}

@Component({
  imports: [FormField, LocationMap],
  selector: 'app-competition-form',
  styleUrl: './competition-form.scss',
  templateUrl: './competition-form.html',
})
export class CompetitionForm {
  // The competition being edited; null while creating one.
  readonly initial = input<CompetitionDto | null>(null);
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  readonly save = output<CreateCompetitionDto>();

  protected readonly editing = computed(() => this.initial() !== null);

  protected readonly form = form(
    signal({
      name: '',
      description: '',
      type: 'Individual' as CompetitionType,
      experienceGained: 1,
      maxParticipants: 2,
      maxTeamSize: 2,
      maxDurationInMinutes: 60,
      gatheringLocation: null as MapLocation | null,
    }),
    (path) => {
      required(path.name, { message: 'Name is required.' });
      maxLength(path.name, 200, { message: 'Name can have at most 200 characters.' });
      required(path.description, { message: 'Description is required.' });
      required(path.experienceGained, { message: 'XP is required.' });
      min(path.experienceGained, 1, { message: 'XP must be at least 1.' });
      validate(path.experienceGained, ({ value }) => wholeNumber(value()));
      required(path.maxParticipants, { message: 'Maximum number is required.' });
      min(path.maxParticipants, 2, { message: 'Maximum number must be at least 2.' });
      validate(path.maxParticipants, ({ value }) => wholeNumber(value()));
      // Only a team competition has a team size, so the hidden field is never invalid.
      validate(path.maxTeamSize, ({ value, valueOf }) =>
        valueOf(path.type) !== 'Team' || (Number.isInteger(value()) && value() >= 2)
          ? null
          : { kind: 'teamSize', message: 'Enter a whole number of at least 2 members.' },
      );
      required(path.maxDurationInMinutes, { message: 'Maximum duration is required.' });
      min(path.maxDurationInMinutes, 1, { message: 'Maximum duration must be at least 1 minute.' });
      validate(path.maxDurationInMinutes, ({ value }) => wholeNumber(value()));
      required(path.gatheringLocation, { message: 'Gathering location is required.' });
    },
  );

  protected readonly isTeam = computed(() => this.form.type().value() === 'Team');

  protected readonly mapLocations = computed<MapLocation[]>(() => {
    const location = this.form.gatheringLocation().value();
    return location === null ? [] : [location];
  });

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the form once, so reloading the competition keeps what was typed but not saved.
      const initial = this.initial();
      if (initial && !this.prefilled) {
        this.prefilled = true;
        this.form().reset({
          name: initial.name,
          description: initial.description,
          type: initial.type,
          experienceGained: initial.experienceGained,
          maxParticipants: initial.maxParticipants,
          maxTeamSize: initial.maxTeamSize ?? 2,
          maxDurationInMinutes: initial.maxDurationInMinutes,
          gatheringLocation: {
            latitude: initial.gatheringLatitude,
            longitude: initial.gatheringLongitude,
          },
        });
      }
    });
  }

  // With one pin allowed, the map reports either that pin or, after a click on it, nothing.
  protected changeMapLocations(locations: MapLocation[]): void {
    this.form.gatheringLocation().value.set(locations[0] ?? null);
    this.form.gatheringLocation().markAsTouched();
  }

  protected submitForm(event: Event): void {
    event.preventDefault();
    if (!this.form().valid()) {
      this.form().markAsTouched();
      focusElement(this.firstInvalidField());
      return;
    }
    const location = this.form.gatheringLocation().value();
    this.save.emit({
      name: this.form.name().value(),
      description: this.form.description().value(),
      type: this.form.type().value(),
      experienceGained: this.form.experienceGained().value(),
      gatheringLatitude: location?.latitude ?? null,
      gatheringLongitude: location?.longitude ?? null,
      maxParticipants: this.form.maxParticipants().value(),
      maxTeamSize: this.isTeam() ? this.form.maxTeamSize().value() : null,
      maxDurationInMinutes: this.form.maxDurationInMinutes().value(),
    });
  }

  // The id of the first field with a message, from the top of the form.
  private firstInvalidField(): string {
    if (!this.form.name().valid()) {
      return 'name';
    }
    if (!this.form.description().valid()) {
      return 'description';
    }
    if (!this.form.experienceGained().valid()) {
      return 'experienceGained';
    }
    if (!this.form.maxParticipants().valid()) {
      return 'maxParticipants';
    }
    if (!this.form.maxTeamSize().valid()) {
      return 'maxTeamSize';
    }
    if (!this.form.maxDurationInMinutes().valid()) {
      return 'maxDurationInMinutes';
    }
    return 'gatheringLocation';
  }
}
