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
