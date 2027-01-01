export type TourDifficulty = 'Easy' | 'Moderate' | 'Hard';

export type TourStatus = 'Draft' | 'Published' | 'Archived';

export type TransportMode = 'Walking' | 'Bicycle' | 'Car';

export interface TransportTimeDto {
  transport: TransportMode;
  minutes: number;
}

export interface GroupSizeDto {
  from: number;
  to: number;
}

export interface TourDto {
  id: string;
  authorId: string;
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  status: TourStatus;
  publishedAt: string | null;
  archivedAt: string | null;
  recommendedGroupSize: GroupSizeDto | null;
  transportTimes: TransportTimeDto[];
}

export interface PublishedTourDto extends TourDto {
  priceInEc: number | null;
}

export interface CreateTourDto {
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  recommendedGroupSize: GroupSizeDto | null;
}

export interface PublishTourDto {
  isFree: boolean | null;
  amount: number | null;
}

export interface GeoLocationDto {
  latitude: number;
  longitude: number;
}

export interface TourLengthDto {
  kilometres: number;
  isStraightLine: boolean;
}

export interface KeyPointDto {
  id: string;
  order: number;
  name: string;
  description: string;
  imageAddress: string;
  location: GeoLocationDto;
  secret: string | null;
  visibleWithoutPurchase: boolean;
  distanceToNextInMetres: number | null;
}

export interface TourKeyPointsDto {
  id: string;
  name: string;
  status: TourStatus;
  keyPoints: KeyPointDto[];
  length: TourLengthDto;
  priceInEc: number | null;
  freeKeyPoints: number | null;
}

export interface KeyPointInputDto {
  name: string;
  description: string;
  imageAddress: string;
  location: GeoLocationDto | null;
  secret: string | null;
  visibleWithoutPurchase: boolean;
}

export interface OfferTrialDto {
  freeKeyPoints: number;
}

export interface DefineKeyPointsDto {
  keyPoints: KeyPointInputDto[];
  length: TourLengthDto;
}

export interface PreviewKeyPointDto {
  name: string;
  description: string;
  imageAddress: string;
  location: GeoLocationDto;
}

export interface TourPreviewDto {
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  recommendedGroupSize: GroupSizeDto | null;
  transportTimes: TransportTimeDto[];
  length: TourLengthDto;
  status: TourStatus;
  isOwnTour: boolean;
  keyPoints: PreviewKeyPointDto[];
  priceInEc: number | null;
  trial: TourTrialDto | null;
  opensWithSubscription: boolean;
}

export type TourTrialState = 'None' | 'Active' | 'Expired';

export interface TourTrialDto {
  offeredFreeKeyPoints: number | null;
  state: TourTrialState;
  expiresAt: string | null;
}

export interface PurchasedTourDetailsDto {
  tour: TourDto;
  keyPoints: PreviewKeyPointDto[];
}

export interface StartTourDto {
  tourId: string;
}

export interface NextKeyPointDto {
  name: string;
  location: GeoLocationDto;
  isLocked: boolean;
  hasRecording: boolean;
}

export interface ReachedKeyPointDto {
  name: string;
  secret: string | null;
  reachedAt: string;
  recording: AudioRecordingDto | null;
}

export interface ActiveTourDto {
  executionId: string;
  tourId: string;
  tourName: string;
  reachedKeyPoints: ReachedKeyPointDto[];
  nextKeyPoint: NextKeyPointDto | null;
  isPurchased: boolean;
}

export type TourExecutionStatus = 'Active' | 'Abandoned' | 'Completed';

export interface TourExecutionDto {
  tourName: string;
  status: TourExecutionStatus;
  endedAt: string | null;
  reachedKeyPoints: ReachedKeyPointDto[];
}

export interface TourNameDto {
  id: string;
  name: string;
}

export type NextTourReason = 'CommonNext' | 'NewestBySameAuthor' | 'MostPopular';

export interface TourSuggestionDto {
  tourId: string;
  name: string;
  reason: NextTourReason;
  userCount: number | null;
  path: TourNameDto[];
}

export type NextTourStatus = 'Suggested' | 'NoSuggestion' | 'Unavailable';

export interface NextTourDto {
  status: NextTourStatus;
  suggestion: TourSuggestionDto | null;
}

export interface RatingCountDto {
  rating: number;
  count: number;
}

export interface ReviewDto {
  id: string;
  touristId: string;
  touristName: string;
  rating: number;
  comment: string;
  images: string[];
  createdAt: string;
  lastEditedAt: string | null;
  completionPercentage: number;
  isMine: boolean;
}

export interface ReviewInputDto {
  rating: number;
  comment: string;
  images: string[];
}

export interface TourReviewsDto {
  averageRating: number | null;
  reviewCount: number;
  ratingCounts: RatingCountDto[];
  reviews: ReviewDto[];
}

export interface AudioRecordingDto {
  audioAddress: string;
  transcript: string;
}

export interface AudioGuideKeyPointDto {
  id: string;
  order: number;
  name: string;
  recording: AudioRecordingDto | null;
}

export interface AudioGuideDto {
  isPublished: boolean;
  keyPoints: AudioGuideKeyPointDto[];
}

export interface RecordKeyPointDto {
  audioAddress: string;
  transcript: string;
}

export interface VisitSlotInputDto {
  transport: TransportMode;
  departure: string;
}

export type AssessmentStatus = 'DeparturePassed' | 'NotYetAvailable' | 'PartlyCovered' | 'Assessed';

export type SlotRating = 'Favourable' | 'ConditionallyFavourable' | 'Unfavourable';

export type AssessmentReasonKind =
  | 'Thunderstorm'
  | 'FreezingRain'
  | 'HeavyPrecipitation'
  | 'StrongWind'
  | 'ExtremeHeat'
  | 'ExtremeCold'
  | 'Precipitation'
  | 'Wind'
  | 'Heat'
  | 'Cold'
  | 'Fog'
  | 'Snow'
  | 'UnknownWeather';

export type WeatherState =
  | 'Clear'
  | 'PartlyCloudy'
  | 'Overcast'
  | 'Fog'
  | 'Drizzle'
  | 'Rain'
  | 'FreezingRain'
  | 'Snow'
  | 'Thunderstorm'
  | 'Unknown';

export interface AssessmentReasonDto {
  kind: AssessmentReasonKind;
  from: string;
  to: string;
}

export interface AssessmentSummaryDto {
  lowestTemperatureCelsius: number;
  highestTemperatureCelsius: number;
  totalPrecipitationMillimetres: number;
  strongestWindKilometresPerHour: number;
}

export type PackingItemKind =
  'Raincoat' | 'Umbrella' | 'WaterproofShoes' | 'Water' | 'SunProtection' | 'WarmJacket' | 'Gloves';

export type PackingReasonKind =
  | 'Thunderstorm'
  | 'Rain'
  | 'Wind'
  | 'Snow'
  | 'Heat'
  | 'Cold'
  | 'LongTour'
  | 'HardTour'
  | 'WalkingTour'
  | 'BicycleTour';

export interface PackingReasonDto {
  kind: PackingReasonKind;
  from: string | null;
  to: string | null;
}

export interface PackingItemDto {
  kind: PackingItemKind;
  reasons: PackingReasonDto[];
}

export interface HourWeatherDto {
  time: string;
  temperatureCelsius: number;
  precipitationMillimetres: number;
  windSpeedKilometresPerHour: number;
  state: WeatherState;
}

export interface SlotAssessmentDto {
  rating: SlotRating;
  reasons: AssessmentReasonDto[];
  summary: AssessmentSummaryDto;
  packingItems: PackingItemDto[];
  hours: HourWeatherDto[];
  source: string;
  retrievedAt: string;
}

export interface AssessmentResultDto {
  status: AssessmentStatus;
  assessment: SlotAssessmentDto | null;
}
