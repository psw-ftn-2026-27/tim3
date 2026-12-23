import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ExperienceData } from '../../module-data';

// The XP bar, the wallet and the cart in the header. Each one is a link to its page, and one
// whose value is null (not loaded, or not for this role) is left out.
@Component({
  imports: [RouterLink],
  selector: 'app-status-chips',
  styleUrl: './status-chips.scss',
  templateUrl: './status-chips.html',
})
export class StatusChips {
  readonly experience = input.required<ExperienceData | null>();
  // From 0 to 100: the way from the current title to the next one.
  readonly titleProgress = input.required<number>();
  readonly balance = input.required<number | null>();
  readonly cartCount = input.required<number | null>();

  protected readonly experienceHint = computed(() => {
    const experience = this.experience();
    if (!experience?.nextTitle) {
      return 'Highest title reached';
    }
    const missing = experience.nextTitle.requiredExperience - experience.totalExperience;
    return `${missing} XP to ${experience.nextTitle.name}`;
  });
}
