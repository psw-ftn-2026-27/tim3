import { Routes } from '@angular/router';
import { SelectClub } from './club-selecting/select-club/select-club';
import { CompetitionList } from './competition-authoring/competition-list/competition-list';
import { CreateCompetition } from './competition-authoring/create-competition/create-competition';
import { EditCompetition } from './competition-authoring/edit-competition/edit-competition';
import { CompetitionLobby } from './competition-lobby-gathering/competition-lobby/competition-lobby';
import { CompetitionRace } from './competition-racing/competition-race/competition-race';
import { ConquestOverview } from './conquest-challenge-authoring/conquest-overview/conquest-overview';
import { MyProgress } from './experience-progress/my-progress/my-progress';
import { GamesHome } from './games-home/games-home';
import { CreateLocationChallenge } from './location-challenge-authoring/create-location-challenge/create-location-challenge';
import { EditLocationChallenge } from './location-challenge-authoring/edit-location-challenge/edit-location-challenge';
import { LocationChallengeList } from './location-challenge-authoring/location-challenge-list/location-challenge-list';
import { LocationChallengeHunt } from './location-challenge-solving/location-challenge-hunt/location-challenge-hunt';
import { AllQuizzes } from './quiz-authoring/all-quizzes/all-quizzes';
import { CreateQuiz } from './quiz-authoring/create-quiz/create-quiz';
import { EditQuiz } from './quiz-authoring/edit-quiz/edit-quiz';
import { PlayQuiz } from './quiz-playing/play-quiz/play-quiz';
import { CreateSocialChallenge } from './social-challenge-authoring/create-social-challenge/create-social-challenge';
import { EditSocialChallenge } from './social-challenge-authoring/edit-social-challenge/edit-social-challenge';
import { SocialChallengeList } from './social-challenge-authoring/social-challenge-list/social-challenge-list';
import { PlaySocialChallenge } from './social-challenge-playing/play-social-challenge/play-social-challenge';
import { CreateThematicChallenge } from './thematic-challenge-authoring/create-thematic-challenge/create-thematic-challenge';
import { EditThematicChallenge } from './thematic-challenge-authoring/edit-thematic-challenge/edit-thematic-challenge';
import { ThematicChallengeList } from './thematic-challenge-authoring/thematic-challenge-list/thematic-challenge-list';
import { ThematicChallengePlay } from './thematic-challenge-solving/thematic-challenge-play/thematic-challenge-play';

export const gamesRoutes: Routes = [
  { path: '', component: GamesHome, data: { startTab: 'quizzes' } },
  { path: 'progress', component: MyProgress },
  { path: 'club-selection', component: SelectClub },
  { path: 'conquest', component: ConquestOverview },
  { path: 'quizzes', component: AllQuizzes },
  { path: 'quizzes/create', component: CreateQuiz },
  { path: 'quizzes/:id', component: EditQuiz },
  { path: 'quizzes/:id/play', component: PlayQuiz },
  { path: 'challenges', component: SocialChallengeList },
  { path: 'challenges/create', component: CreateSocialChallenge },
  { path: 'challenges/:id/edit', component: EditSocialChallenge },
  { path: 'challenges/:id/play', component: PlaySocialChallenge },
  { path: 'location-challenges', component: LocationChallengeList },
  { path: 'location-challenges/create', component: CreateLocationChallenge },
  { path: 'location-challenges/:id/edit', component: EditLocationChallenge },
  // Location challenges are played from a tab of the Games page; this path opens that tab.
  { path: 'location-challenges/play', component: GamesHome, data: { startTab: 'location' } },
  { path: 'location-challenges/:id/play', component: LocationChallengeHunt },
  { path: 'thematic-challenges', component: ThematicChallengeList },
  { path: 'thematic-challenges/create', component: CreateThematicChallenge },
  { path: 'thematic-challenges/:id/edit', component: EditThematicChallenge },
  { path: 'thematic-challenges/:id/play', component: ThematicChallengePlay },
  // Adding to a chain reuses the create page of the challenge's type, which reads the thematic challenge's id.
  { path: 'thematic-challenges/:thematicChallengeId/add/quiz', component: CreateQuiz },
  {
    path: 'thematic-challenges/:thematicChallengeId/add/location-challenge',
    component: CreateLocationChallenge,
  },
  {
    path: 'thematic-challenges/:thematicChallengeId/add/social-challenge',
    component: CreateSocialChallenge,
  },
  { path: 'competitions', component: CompetitionList },
  { path: 'competitions/create', component: CreateCompetition },
  { path: 'competitions/:id/edit', component: EditCompetition },
  { path: 'lobbies/:id', component: CompetitionLobby },
  { path: 'lobbies/:id/play', component: CompetitionRace },
  // The same create pages add to a competition's chain, and then read the competition's id.
  { path: 'competitions/:competitionId/add/quiz', component: CreateQuiz },
  {
    path: 'competitions/:competitionId/add/location-challenge',
    component: CreateLocationChallenge,
  },
  { path: 'competitions/:competitionId/add/social-challenge', component: CreateSocialChallenge },
];
