export interface CacheOverviewDto {
  name: string;
  entryCount: number;
  maxEntries: number;
  hits: number;
  misses: number;
  hitRatio: number | null;
}

export interface MetricPartDto {
  from: string;
  to: string;
  value: number;
}

export interface MetricDto {
  value: number;
  previousValue: number;
  changePercent: number | null;
  parts: MetricPartDto[];
}

export interface SalesDto {
  revenueInEc: MetricDto;
  soldTours: MetricDto;
}

export interface TourActivityDto {
  startedTours: MetricDto;
  completedTours: MetricDto;
}

export interface ChallengesDto {
  solvedChallenges: MetricDto;
}

export interface ClubsDto {
  activeClubs: MetricDto;
}

export type FunnelTransition = 'PurchaseToStart' | 'StartToCompletion';

export interface FunnelDto {
  purchased: number;
  started: number;
  completed: number;
  startedPercent: number | null;
  completedPercent: number | null;
  biggestLoss: FunnelTransition | null;
  averageHoursToStart: number | null;
  averageHoursToCompletion: number | null;
}

export type TourStatus = 'Published' | 'Archived';

export type TourSortColumn = 'Revenue' | 'SoldTours' | 'CompletionPercent';

export interface TourPerformanceDto {
  tourId: string;
  name: string;
  status: TourStatus;
  revenueInEc: number;
  soldTours: number;
  completionPercent: number | null;
}
