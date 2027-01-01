export type QuizStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';
export type SocialChallengeStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export type ChainKind = 'ThematicChallenge' | 'Competition';

export interface ChainMembershipDto {
  kind: ChainKind;
  chainId: string;
}

export interface SocialChallengeDto {
  id: string;
  name: string;
  status: SocialChallengeStatus;
  activePeriodStart: string;
  activePeriodEnd: string;
  peopleRequired: number;
  gatheringRadius: number;
  experienceGained: number;
  endMessage: string;
  latitude: number | null;
  longitude: number | null;
  chainMembership: ChainMembershipDto | null;
}

export interface CreateSocialChallengeDto {
  name: string;
  activePeriodStart: string;
  activePeriodEnd: string;
  peopleRequired: number;
  gatheringRadius: number;
  experienceGained: number;
  endMessage: string;
  latitude: number | null;
  longitude: number | null;
  chainMembership: ChainMembershipDto | null;
}

export interface UpdateSocialChallengeDto {
  name: string;
  activePeriodStart: string;
  activePeriodEnd: string;
  peopleRequired: number;
  gatheringRadius: number;
  experienceGained: number;
  endMessage: string;
  latitude: number | null;
  longitude: number | null;
}

export interface AnswerDto {
  text: string;
  isCorrect: boolean;
}

export interface LocationDto {
  latitude: number;
  longitude: number;
}

export interface QuestionDto {
  id: string;
  text: string;
  answers: AnswerDto[];
}

export interface QuizDto {
  id: string;
  authorId: string;
  title: string;
  description: string;
  experiencePoints: number;
  status: QuizStatus;
  location: LocationDto | null;
  questions: QuestionDto[];
  chainMembership: ChainMembershipDto | null;
}

export interface CreateQuizDto {
  title: string;
  description: string;
  experiencePoints: number;
  chainMembership: ChainMembershipDto | null;
}

export interface UpdateQuizDetailsDto {
  title: string;
  description: string;
  experiencePoints: number;
  location: LocationDto | null;
}

export interface QuestionInputDto {
  text: string;
  answers: AnswerDto[];
}

export interface LocationChallengeSummaryDto {
  id: string;
  name: string;
  experienceGained: number;
  hiddenPointCount: number;
}

export interface HiddenPointDto {
  id: string;
  photo: string;
  latitude: number;
  longitude: number;
}

export interface LocationChallengeDto {
  id: string;
  name: string;
  startLatitude: number;
  startLongitude: number;
  experienceGained: number;
  hiddenPoints: HiddenPointDto[];
  chainMembership: ChainMembershipDto | null;
}

export interface CreateHiddenPointDto {
  photo: string;
  latitude: number;
  longitude: number;
}

export interface CreateLocationChallengeDto {
  name: string;
  startLatitude: number;
  startLongitude: number;
  experienceGained: number;
  hiddenPoints: CreateHiddenPointDto[];
  chainMembership: ChainMembershipDto | null;
}

export interface UpdateLocationChallengeDto {
  name: string;
  startLatitude: number;
  startLongitude: number;
  experienceGained: number;
  hiddenPoints: CreateHiddenPointDto[];
}

export type LocationChallengeState = 'NotStarted' | 'Active' | 'Solved';

export interface LocationChallengeToSolveDto {
  id: string;
  name: string;
  startLatitude: number;
  startLongitude: number;
  experienceGained: number;
  state: LocationChallengeState;
}

export interface SearchCircleDto {
  centerLatitude: number;
  centerLongitude: number;
  radius: number;
}

export interface HiddenPointClueDto {
  id: string;
  photo: string;
  discovered: boolean;
  latitude: number | null;
  longitude: number | null;
}

export interface LocationChallengeHuntDto {
  id: string;
  name: string;
  experienceGained: number;
  state: LocationChallengeState;
  searchCircle: SearchCircleDto | null;
  hiddenPoints: HiddenPointClueDto[];
  thematicChallengeId: string | null;
}

export interface PublishedQuizDto {
  id: string;
  title: string;
  description: string;
  experiencePoints: number;
  location: LocationDto;
  questionCount: number;
  isSolved: boolean;
  correctAnswerCount: number;
}

export interface PlayQuestionDto {
  id: string;
  position: number;
  text: string;
  answers: string[];
}

export interface LockedQuestionDto {
  id: string;
  position: number;
  text: string;
  answers: string[];
  chosenAnswerIndex: number;
}

export interface QuizPlayDto {
  quizId: string;
  title: string;
  pass: number;
  questionCount: number;
  currentQuestion: PlayQuestionDto | null;
  lastAnswerCorrect: boolean | null;
  lockedQuestions: LockedQuestionDto[];
  correctAnswerCount: number;
  experienceGained: number | null;
  thematicChallengeId: string | null;
}

export interface SubmitAnswerDto {
  questionId: string;
  answerIndex: number;
}

export interface PublishedSocialChallengeDto {
  id: string;
  name: string;
  activePeriodStart: string;
  activePeriodEnd: string;
  peopleRequired: number;
  latitude: number;
  longitude: number;
  solvedCount: number;
}

export type SocialChallengeExecutionStatus = 'Active' | 'Solved' | 'Expired' | 'Deactivated';

export interface SocialChallengeExecutionDto {
  status: SocialChallengeExecutionStatus;
  activeCount: number;
  peopleRequired: number;
  endMessage: string | null;
  experienceGained: number | null;
  thematicChallengeId: string | null;
}

export type PlaceKind = 'City' | 'Country';
export type ThematicChallengeKind = 'Weekly' | 'Monthly';
export type ThematicChallengeStatus = 'Draft' | 'Published';
export type ChainChallengeType = 'Quiz' | 'SocialChallenge' | 'LocationChallenge';

export interface ThematicChallengeFilterDto {
  kind: ThematicChallengeKind | null;
}

export interface ThematicChallengeSummaryDto {
  id: string;
  name: string;
  kind: ThematicChallengeKind;
  placeKind: PlaceKind;
  placeName: string;
  status: ThematicChallengeStatus;
  publishedAt: string | null;
  deadline: string | null;
  expired: boolean;
}

export interface CurrentThematicChallengeDto {
  id: string;
  name: string;
  image: string | null;
}

export interface CurrentThematicChallengesDto {
  weekly: CurrentThematicChallengeDto | null;
  monthly: CurrentThematicChallengeDto | null;
}

export interface ChainChallengeDto {
  id: string;
  type: ChainChallengeType;
  name: string;
  experienceGained: number;
}

export interface ThematicChallengeDto {
  id: string;
  name: string;
  description: string | null;
  kind: ThematicChallengeKind;
  placeKind: PlaceKind;
  placeName: string;
  experienceGained: number;
  image: string | null;
  status: ThematicChallengeStatus;
  chain: ChainChallengeDto[];
}

export interface CreateThematicChallengeDto {
  name: string;
  description: string | null;
  placeKind: PlaceKind;
  placeName: string;
  experienceGained: number;
  image: string | null;
}

export interface UpdateThematicChallengeDto {
  name: string;
  description: string | null;
  placeKind: PlaceKind;
  placeName: string;
  experienceGained: number;
  image: string | null;
}

export type CompetitionType = 'Individual' | 'Team';
export type CompetitionStatus = 'Draft' | 'Active' | 'Retired' | 'Archived';

export interface CompetitionSummaryDto {
  id: string;
  name: string;
  type: CompetitionType;
  experienceGained: number;
  status: CompetitionStatus;
}

export interface CompetitionChallengeDto {
  id: string;
  type: ChainChallengeType;
  name: string;
  latitude: number | null;
  longitude: number | null;
}

export interface CompetitionDto {
  id: string;
  name: string;
  description: string;
  type: CompetitionType;
  status: CompetitionStatus;
  experienceGained: number;
  gatheringLatitude: number;
  gatheringLongitude: number;
  maxParticipants: number;
  maxTeamSize: number | null;
  maxDurationInMinutes: number;
  chain: CompetitionChallengeDto[];
}

export interface CreateCompetitionDto {
  name: string;
  description: string;
  type: CompetitionType;
  experienceGained: number;
  gatheringLatitude: number | null;
  gatheringLongitude: number | null;
  maxParticipants: number;
  maxTeamSize: number | null;
  maxDurationInMinutes: number;
}

export interface EditCompetitionDto {
  name: string;
  description: string;
  experienceGained: number;
  gatheringLatitude: number | null;
  gatheringLongitude: number | null;
  maxParticipants: number;
  maxTeamSize: number | null;
  maxDurationInMinutes: number;
}

export type LobbyState = 'Waiting' | 'Countdown' | 'Playing' | 'Closed';

export interface ActiveCompetitionDto {
  id: string;
  name: string;
  description: string;
  type: CompetitionType;
  experienceGained: number;
  gatheringLatitude: number;
  gatheringLongitude: number;
  lobbyId: string | null;
  lobbyState: LobbyState | null;
  lastFinishedLobbyId: string | null;
}

export interface LobbyPlayerDto {
  explorerId: string;
  displayName: string;
  teamId: string | null;
}

export interface LobbyTeamDto {
  id: string;
  name: string;
  createdBy: string;
}

export interface LobbyDto {
  id: string;
  state: LobbyState;
  secondsLeft: number | null;
  openedBy: string;
  hostId: string;
  hostName: string;
  players: LobbyPlayerDto[];
  teams: LobbyTeamDto[];
  competition: CompetitionDto;
}

export interface TeamNameDto {
  name: string;
}

export type RaceState = 'Playing' | 'Closed';

export interface RaceChallengeDto {
  id: string;
  type: ChainChallengeType;
  name: string;
  latitude: number | null;
  longitude: number | null;
  isSolved: boolean;
}

export interface RaceParticipantDto {
  id: string;
  name: string;
  isMine: boolean;
  place: number | null;
  solvedCount: number;
  finishedAt: string | null;
}

export interface RaceDto {
  lobbyId: string;
  competitionName: string;
  competitionType: CompetitionType;
  state: RaceState;
  secondsLeft: number | null;
  isCompeting: boolean;
  experienceGained: number | null;
  challenges: RaceChallengeDto[];
  participants: RaceParticipantDto[];
}

export interface TotalExperienceDto {
  totalExperience: number;
  currentTitle: string;
}

export type ExperienceSource =
  'Quiz' | 'LocationChallenge' | 'SocialChallenge' | 'ThematicChallenge' | 'Competition';

export interface TitleDto {
  name: string;
  requiredExperience: number;
}

export interface ReachedTitleDto {
  name: string;
  requiredExperience: number;
  reachedAt: string;
}

export interface ExperienceProgressDto {
  totalExperience: number;
  currentTitle: TitleDto;
  nextTitle: TitleDto | null;
  experienceToNextTitle: number | null;
  titleHistory: ReachedTitleDto[];
}

export interface ExperienceGainDto {
  source: ExperienceSource;
  experience: number;
  gainedAt: string;
  lobbyId: string | null;
}

export type PersonalGoalType = 'CollectExperience' | 'SolveChallenges';
export type PersonalGoalStatus = 'Active' | 'Fulfilled' | 'Expired';

export interface PersonalGoalDto {
  id: string;
  type: PersonalGoalType;
  challengeType: ExperienceSource | null;
  targetValue: number;
  progress: number;
  createdAt: string;
  deadline: string;
  status: PersonalGoalStatus;
  fulfilledAt: string | null;
}

export interface GoalTypeStatisticsDto {
  type: PersonalGoalType;
  fulfilledPercentage: number | null;
}

export interface GoalStatisticsDto {
  byType: GoalTypeStatisticsDto[];
  averageFulfillmentHours: number | null;
}

export interface PersonalGoalsDto {
  active: PersonalGoalDto[];
  history: PersonalGoalDto[];
  statistics: GoalStatisticsDto;
}

export interface CreateGoalDto {
  type: PersonalGoalType;
  challengeType: ExperienceSource | null;
  targetValue: number;
  deadline: string;
}

export interface EditGoalDto {
  targetValue: number;
  deadline: string;
}

export type ChainChallengeState = 'Available' | 'Active' | 'Locked' | 'Solved';

export interface CurrentThematicChallengeToSolveDto {
  id: string;
  name: string;
  image: string | null;
  deadline: string;
  isSolved: boolean;
}

export interface CurrentThematicChallengesToSolveDto {
  weekly: CurrentThematicChallengeToSolveDto | null;
  monthly: CurrentThematicChallengeToSolveDto | null;
}

export interface ChainChallengeToSolveDto {
  id: string;
  type: ChainChallengeType;
  name: string;
  experienceGained: number;
  state: ChainChallengeState;
  description: string | null;
  location: LocationDto | null;
}

export interface ThematicChallengePlayDto {
  id: string;
  name: string;
  placeKind: PlaceKind;
  placeName: string;
  experienceGained: number;
  deadline: string;
  isSolved: boolean;
  experienceEarned: number;
  chain: ChainChallengeToSolveDto[];
}

export interface QuizConquestDto {
  isForConquest: boolean;
  hasLocation: boolean;
  neighbourhoodName: string | null;
}

export interface LocationChallengeConquestDto {
  isForConquest: boolean;
  neighbourhoodName: string | null;
}

export interface ConquestQuizDto {
  id: string;
  title: string;
  status: QuizStatus;
}

export interface ConquestLocationChallengeDto {
  id: string;
  name: string;
}

export interface ConquestNeighbourhoodDto {
  id: string;
  name: string;
  quizzes: ConquestQuizDto[];
  locationChallenges: ConquestLocationChallengeDto[];
}

export interface ConquestOverviewDto {
  neighbourhoods: ConquestNeighbourhoodDto[];
  quizzesOutsideNeighbourhoods: ConquestQuizDto[];
  locationChallengesOutsideNeighbourhoods: ConquestLocationChallengeDto[];
}

export interface SelectableClubDto {
  id: string;
  name: string;
}

export interface SelectedClubDto {
  id: string;
  name: string | null;
  lockedUntil: string;
  isValid: boolean;
}

export interface ClubSelectionDto {
  selected: SelectedClubDto | null;
  selectableClubs: SelectableClubDto[];
}

export interface SelectClubDto {
  clubId: string;
}
