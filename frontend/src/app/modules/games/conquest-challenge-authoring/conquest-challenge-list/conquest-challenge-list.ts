import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ConquestLocationChallengeDto, ConquestQuizDto } from '../../api/games-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-conquest-challenge-list',
  styleUrl: './conquest-challenge-list.scss',
  templateUrl: './conquest-challenge-list.html',
})
export class ConquestChallengeList {
  readonly quizzes = input.required<ConquestQuizDto[]>();
  readonly locationChallenges = input.required<ConquestLocationChallengeDto[]>();
}
