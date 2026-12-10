import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

// The explorer's total XP and current title, as a link to the progress page.
// The page that shows it reads the total and passes it down with its loading state.
@Component({
  imports: [RouterLink],
  selector: 'app-experience-bar',
  styleUrl: './experience-bar.scss',
  templateUrl: './experience-bar.html',
})
export class ExperienceBar {
  readonly totalExperience = input.required<number>();
  readonly currentTitle = input.required<string>();
  readonly loading = input.required<boolean>();
  readonly failed = input.required<boolean>();
}
