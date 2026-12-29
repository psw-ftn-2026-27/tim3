import { Component, input, output } from '@angular/core';
import { ProfileLoadError } from '../../follow-management/profile-load-error/profile-load-error';

// The card below the profile form where the user decides whether their data helps suggest
// people and tours to others. The choice is saved at once, apart from the form; the page
// sends the command and reads the settings again.
@Component({
  imports: [ProfileLoadError],
  selector: 'app-recommendation-settings',
  styleUrl: './recommendation-settings.scss',
  templateUrl: './recommendation-settings.html',
})
export class RecommendationSettings {
  // null until the settings arrive, and when they could not be loaded.
  readonly hasOptedOut = input.required<boolean | null>();
  readonly loadFailed = input.required<boolean>();
  readonly loadErrorStatus = input.required<number | null>();
  readonly pending = input.required<boolean>();
  // The message of a command that failed.
  readonly error = input.required<string | null>();

  readonly optOut = output();
  readonly optIn = output();
  readonly retry = output();
}
