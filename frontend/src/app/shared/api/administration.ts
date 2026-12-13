export interface CacheOverviewDto {
  name: string;
  entryCount: number;
  maxEntries: number;
  hits: number;
  misses: number;
  hitRatio: number | null;
}
