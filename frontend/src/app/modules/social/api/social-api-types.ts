import { PageResult } from '../../../shared/api/page-result';

export type BlogStatus = 'Draft' | 'Published' | 'Closed';

export type VoteType = 'Up' | 'Down';

export interface CommentDto {
  id: string;
  userId: string;
  text: string;
  createdAt: string;
  authorDisplayName: string;
  lastModifiedAt: string;
  editableUntil: string;
}

export interface BlogDto {
  id: string;
  authorId: string;
  authorDisplayName: string;
  title: string;
  description: string;
  createdAt: string;
  lastModifiedAt: string;
  images: string[];
  status: BlogStatus;
  comments: CommentDto[];
  currentUserVote: VoteType | null;
  score: number;
  tourId: string | null;
  tourName: string | null;
}

export interface TourBlogsDto {
  tourName: string | null;
  highlighted: BlogDto[];
  blogs: PageResult<BlogDto>;
}

export interface AvailableTourDto {
  tourId: string;
  name: string;
}

export interface CastVoteDto {
  type: VoteType;
}

export interface CreateBlogDto {
  title: string;
  description: string;
  images: string[] | null;
  tourId: string | null;
}

export interface UpdateBlogDto {
  title: string;
  description: string;
  images: string[] | null;
  tourId: string | null;
}

export interface CreateCommentDto {
  text: string;
}

export interface UpdateCommentDto {
  text: string;
}

export interface ClubDto {
  id: string;
  ownerId: string;
  name: string;
  description: string;
  images: string[];
  isMember: boolean;
}

export interface CreateClubDto {
  name: string;
  description: string;
  images: string[];
}

export interface UpdateClubDto {
  name: string;
  description: string;
  images: string[];
}

export type RelationKind = 'CanFollow' | 'Pending' | 'Following' | 'BlockedUntil' | 'Self';

export type FollowRequestStatus = 'Pending' | 'Accepted' | 'Rejected';

export interface RelationDto {
  kind: RelationKind;
  requestId: string | null;
  availableFrom: string | null;
}

export interface FoundUserDto {
  userId: string;
  displayName: string;
  avatarUrl: string | null;
  relation: RelationDto;
}

export interface SentFollowRequestDto {
  id: string;
  recipientId: string;
  recipientDisplayName: string;
  recipientAvatarUrl: string | null;
  sentAt: string;
  status: FollowRequestStatus;
}

export interface IncomingFollowRequestDto {
  id: string;
  senderId: string;
  senderDisplayName: string;
  senderAvatarUrl: string | null;
  sentAt: string;
}

export interface SendFollowRequestDto {
  recipientId: string;
}

export interface FollowSuggestionDto {
  userId: string;
  displayName: string;
  avatarUrl: string | null;
  hasSharedFollows: boolean;
  sharedFollowCount: number | null;
  sharedClubNames: string[];
}

export interface FollowSuggestionsDto {
  isAvailable: boolean;
  suggestions: FollowSuggestionDto[];
}

export interface RecommendationSettingsDto {
  hasOptedOut: boolean;
}

export interface ProfileSummaryDto {
  followerCount: number;
  followingCount: number;
}

export type ProfileVisibility = 'Everyone' | 'FollowersOnly';

export interface MyIdentityDto {
  avatarUrl: string | null;
  bio: string;
  bioVisibility: ProfileVisibility;
  readinessStatus: string;
  readinessStatusVisibility: ProfileVisibility;
  completedToursVisibility: ProfileVisibility;
  achievementsVisibility: ProfileVisibility;
}

export interface UpdateIdentityDto {
  avatarUrl: string | null;
  bio: string;
  bioVisibility: ProfileVisibility;
  readinessStatus: string;
  readinessStatusVisibility: ProfileVisibility;
  completedToursVisibility: ProfileVisibility;
  achievementsVisibility: ProfileVisibility;
}

export interface ConnectedUserDto {
  userId: string;
  displayName: string;
  avatarUrl: string | null;
}

export interface CompletedTourDto {
  name: string;
  difficulty: string;
}

export interface AchievementsDto {
  currentTitle: string;
  totalExperience: number;
  earnedTitles: string[];
}

export interface ViewedProfileDto {
  userId: string;
  displayName: string;
  avatarUrl: string | null;
  bio: string | null;
  readinessStatus: string | null;
  followerCount: number;
  followingCount: number;
  completedTours: CompletedTourDto[] | null;
  achievements: AchievementsDto | null;
  relation: RelationDto;
}

export type ConnectionKind = 'None' | 'SharedFollows' | 'Distant';

export interface ConnectionDto {
  kind: ConnectionKind;
  sharedFollowCount: number | null;
}

export type MembershipState = 'None' | 'Pending' | 'Member';

export type MemberRole = 'Owner' | 'Moderator' | 'Member';

export interface ClubUserDto {
  userId: string;
  displayName: string;
  avatarUrl: string | null;
}

export interface ClubMemberDto {
  userId: string;
  displayName: string;
  role: MemberRole;
  avatarUrl: string | null;
}

export interface ClubDetailsDto {
  id: string;
  ownerId: string;
  name: string;
  description: string;
  images: string[];
  members: ClubMemberDto[];
  membership: MembershipState;
  role: MemberRole | null;
  pendingRequests: ClubUserDto[];
}

export interface ReceivedInvitationDto {
  clubId: string;
  clubName: string;
}

export type EntryKind = 'Outing' | 'Competition';

export type Placement = 'FirstPlace' | 'SecondPlace' | 'ThirdPlace' | 'Participation';

export interface ChronicleFilterDto {
  kind: EntryKind | null;
  year: number | null;
  month: number | null;
  text: string | null;
}

export interface ChronicleMonthDto {
  year: number;
  month: number;
  entryCount: number;
}

export interface ChronicleEntryDto {
  id: string;
  clubId: string;
  authorId: string;
  title: string;
  outingDate: string;
  place: string;
  description: string;
  images: string[];
  participants: ClubUserDto[];
  kind: EntryKind;
  placement: Placement | null;
  isFromAdventCalendar: boolean;
}

export interface RecordChronicleEntryDto {
  title: string;
  outingDate: string;
  place: string;
  description: string;
  images: string[];
  participantIds: string[];
  kind: EntryKind;
  placement: Placement | null;
}

export interface EditChronicleEntryDto {
  title: string;
  outingDate: string;
  place: string;
  description: string;
  images: string[];
  participantIds: string[];
  kind: EntryKind;
  placement: Placement | null;
}

export type ActivityRating = 'Active' | 'ModeratelyActive' | 'Inactive';

export interface ActiveMemberDto {
  userId: string;
  displayName: string;
  participations: number;
}

export interface ClubActivityDto {
  totalOutings: number;
  outingsInLastThreeMonths: number;
  averageParticipants: number;
  mostActiveMembers: ActiveMemberDto[];
  busiestMonth: string | null;
  rating: ActivityRating;
}

export type PuzzleKind = 'Question' | 'ForeignLanguageMessage' | 'ScrambledLetters' | 'Riddle';

export interface ScheduleOutingParcelDto {
  day: string;
  kind: PuzzleKind;
  text: string;
  acceptedAnswers: string[];
}

export interface ScheduleOutingDto {
  title: string;
  departureDate: string;
  meetingPlace: string;
  gatheringTime: string | null;
  whatToBring: string;
  destination: string;
  parcels: ScheduleOutingParcelDto[];
}

export interface OutingAnnouncementDto {
  id: string;
  title: string;
  departureDate: string;
  meetingPlace: string;
  gatheringTime: string;
  whatToBring: string;
  canCancel: boolean;
  canWrapUp: boolean;
}

export interface ScheduledOutingDto {
  announcement: OutingAnnouncementDto | null;
}

export type ParcelState = 'Past' | 'Today' | 'Locked';

export interface CalendarParcelDto {
  day: string;
  state: ParcelState;
  isOpened: boolean;
  isSolved: boolean;
  kind: PuzzleKind | null;
  text: string | null;
}

export interface OutingCalendarDto {
  outingId: string;
  showsInvitation: boolean;
  canSolve: boolean;
  destination: string | null;
  parcels: CalendarParcelDto[];
}

export interface ClubCalendarDto {
  calendar: OutingCalendarDto | null;
}

export interface SubmitAnswerDto {
  answer: string;
}

export interface AnswerOutcomeDto {
  isCorrect: boolean;
}

export interface AwaitingOutingDto {
  id: string;
  title: string;
  departureDate: string;
}

export interface HardestPuzzleDto {
  day: string;
  text: string;
  solvedShare: number;
  wrongAttemptsPerAttempter: number;
}

export interface TopSolverDto {
  userId: string;
  displayName: string;
  solved: number;
  wrongAttempts: number;
}

export interface OutingStatisticsDto {
  participantCount: number;
  participationShare: number;
  solvedAllCount: number;
  averageSolved: number;
  hardestPuzzle: HardestPuzzleDto | null;
  topSolvers: TopSolverDto[];
}

export interface WrapUpMemberDto {
  userId: string;
  displayName: string;
  hasParticipated: boolean;
}

export interface OutingWrapUpDto {
  outingId: string;
  title: string;
  departureDate: string;
  destination: string;
  giftCount: number;
  statistics: OutingStatisticsDto;
  members: WrapUpMemberDto[];
  isRecorded: boolean;
}

export interface RecordAttendanceDto {
  participantIds: string[];
  description: string;
}
