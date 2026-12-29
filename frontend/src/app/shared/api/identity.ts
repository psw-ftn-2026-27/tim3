import { ProblemDetails } from './problem-details';

export interface AccountSummaryDto {
  userId: string;
  displayName: string;
  isBanned: boolean;
  bannedUntil: string | null;
}

export type BanDuration = 'SevenDays' | 'ThirtyDays' | 'Permanent';

export interface BanDto {
  id: string;
  duration: BanDuration;
  reason: string;
  bannedBy: string;
  bannedAt: string;
  bannedUntil: string | null;
  liftedBy: string | null;
  liftedAt: string | null;
}

export interface AccountDetailsDto {
  userId: string;
  displayName: string;
  isAdministrator: boolean;
  isBanned: boolean;
  bannedUntil: string | null;
  bans: BanDto[];
}

export interface BanAccountDto {
  duration: BanDuration;
  reason: string;
}

export interface BannedProblemDetails extends ProblemDetails {
  reason: 'Banned';
  banReason: string;
  bannedUntil: string | null;
}
