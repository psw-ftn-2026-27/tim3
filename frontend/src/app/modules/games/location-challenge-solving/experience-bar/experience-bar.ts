import { Component, input } from '@angular/core';

// The explorer's total XP. The page that shows it reads the total and passes it down with its loading state.
@Component({
  selector: 'app-experience-bar',
  styleUrl: './experience-bar.scss',
  templateUrl: './experience-bar.html',
})
export class ExperienceBar {
  readonly totalExperience = input.required<number>();
  readonly loading = input.required<boolean>();
  readonly failed = input.required<boolean>();
}
