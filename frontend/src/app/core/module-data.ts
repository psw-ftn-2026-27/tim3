// What the header and the home page read from the feature modules. The platform shows these
// facts on every page, so it asks the modules' existing endpoints directly. Each interface
// lists only the fields shown there; the full DTO is mirrored in the module's own api/ folder.
// A module that changes one of these fields on the server tells the platform team.

// Games: GET /api/games/experience/progress
export interface ExperienceData {
  totalExperience: number;
  currentTitle: { name: string; requiredExperience: number };
  nextTitle: { name: string; requiredExperience: number } | null;
}

// Games: GET /api/games/thematic-challenges/solving/current
export interface CurrentChallengesData {
  weekly: ChallengeData | null;
  monthly: ChallengeData | null;
}

export interface ChallengeData {
  id: string;
  name: string;
  deadline: string;
  isSolved: boolean;
}

// Payment: GET /api/payment/wallet/me
export interface WalletData {
  balance: number;
}

// Payment: GET /api/payment/subscription; tier is null on Free.
export interface SubscriptionData {
  tier: 'Rare' | 'Epic' | null;
}

// Exploration: GET /api/exploration/tours/published
export interface TourData {
  id: string;
  name: string;
  description: string;
  difficulty: 'Easy' | 'Moderate' | 'Hard';
}

// Exploration: GET /api/exploration/tours/mine
export interface OwnTourData {
  id: string;
  name: string;
  description: string;
  status: 'Draft' | 'Published' | 'Archived';
}

// Exploration: GET /api/exploration/tour-executions/active
export interface ActiveTourData {
  tourName: string;
  reachedKeyPoints: unknown[];
  nextKeyPoint: { name: string } | null;
}

// Social: GET /api/social/blogs/published
export interface BlogData {
  id: string;
  title: string;
  createdAt: string;
  comments: unknown[];
  score: number;
}
