import { Component, input } from '@angular/core';
import { AchievementsDto, CompletedTourDto } from '../../api/social-api-types';

@Component({
  selector: 'app-earned-identity',
  styleUrl: './earned-identity.scss',
  templateUrl: './earned-identity.html',
})
export class EarnedIdentity {
  readonly completedTours = input<CompletedTourDto[] | null>(null);
  readonly achievements = input<AchievementsDto | null>(null);
}
