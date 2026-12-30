import { PageResult } from '../../../shared/api/page-result';

export type WalletTransactionKind =
  | 'Deposit'
  | 'Reversal'
  | 'Purchase'
  | 'GiftCardPurchase'
  | 'PartnerCommission'
  | 'SaleEarnings'
  | 'SubscriptionPayment'
  | 'SubscriptionEarnings';

export interface WalletTransactionDto {
  id: string;
  amount: number;
  occurredAt: string;
  kind: WalletTransactionKind;
  tourId: string | null;
  discountInEc: number;
  giftCardInEc: number;
  bundleId: string | null;
  isReversed: boolean;
  productName: string | null;
  paidInEc: number | null;
  authorSharePercent: number | null;
  partnerCommissionInEc: number | null;
  subscriptionTier: SubscriptionTier | null;
  subscriptionDiscountInEc: number;
  // Only for Epic earnings: the month that was shared out and how many tours shared it.
  periodStartsAt: string | null;
  periodEndsAt: string | null;
  payoutTourCount: number | null;
}

export interface WalletDto {
  balance: number;
  transactions: PageResult<WalletTransactionDto>;
}

export interface UserWalletSummaryDto {
  userId: string;
  displayName: string;
  balance: number;
}

export interface DepositEcDto {
  amount: number;
}

export interface CartTourDto {
  tourId: string;
  name: string;
  priceInEc: number;
  isOwned: boolean;
}

export interface OrderItemDto {
  productId: string;
  tourId: string | null;
  name: string;
  priceInEc: number;
  discountedPriceInEc: number;
  bundleId: string | null;
  ownershipDiscountInEc: number;
  personalizedPriceInEc: number;
  giftCardInEc: number;
  tours: CartTourDto[];
  subscriptionDiscountInEc: number;
}

export type CouponNotAppliedReason =
  | 'Expired'
  | 'AlreadyUsed'
  | 'NoMatchingItem'
  | 'BetterCouponApplied'
  | 'DiscountTooSmall'
  | 'BetterSubscriptionDiscount';

export interface CartCouponDto {
  couponId: string;
  code: string;
  isApplied: boolean;
  tourId: string | null;
  tourName: string | null;
  discountInEc: number;
  notAppliedReason: CouponNotAppliedReason | null;
  productId: string | null;
}

export type GiftCardNotAppliedReason = 'Expired' | 'Redeemed' | 'NotRecipient' | 'TotalIsZero';

export interface CartGiftCardDto {
  giftCardId: string;
  amountInEc: number;
  isApplied: boolean;
  appliedInEc: number;
  unusedInEc: number;
  notAppliedReason: GiftCardNotAppliedReason | null;
}

export interface ShoppingCartDto {
  items: OrderItemDto[];
  coupons: CartCouponDto[];
  giftCard: CartGiftCardDto | null;
  totalInEc: number;
  discountedTotalInEc: number;
  totalFromWalletInEc: number;
  ownershipDiscountInEc: number;
  confirmation: CartConfirmationDto;
  subscriptionDiscountInEc: number;
}

export interface EnterCouponDto {
  code: string;
}

export interface AddRecommendedTourDto {
  collectionCode: string;
  productId: string;
}

export interface CheckoutDto {
  seenTotalInEc: number;
  confirmation: CartConfirmationDto | null;
}

export interface CartConfirmationDto {
  appliedGiftCardId: string | null;
  unusedGiftCardInEc: number;
  items: CartConfirmationLineDto[];
}

export interface CartConfirmationLineDto {
  productId: string;
  priceInEc: number;
  ownershipDiscountInEc: number;
  couponId: string | null;
  couponDiscountInEc: number;
  subscriptionDiscountInEc: number;
  giftCardInEc: number;
  tourIdsToAcquire: string[];
}

export interface GiftCardForCartDto {
  id: string;
  amount: number;
  expiresAt: string;
}

export interface ProductForCartDto {
  tourId: string;
  name: string;
  priceInEc: number;
}

export type GiftCardStatus = 'Valid' | 'Expired' | 'Redeemed';

export interface PurchasedGiftCardDto {
  id: string;
  recipientId: string;
  recipientDisplayName: string;
  amount: number;
  message: string | null;
  expiresAt: string;
  status: GiftCardStatus;
}

export interface RecipientDto {
  userId: string;
  displayName: string;
}

export interface BuyGiftCardDto {
  recipientId: string;
  amount: number;
  message: string | null;
}

export interface ReceivedGiftCardDto {
  id: string;
  buyerId: string;
  buyerDisplayName: string;
  amount: number;
  message: string | null;
  expiresAt: string;
  status: GiftCardStatus;
}

export interface CouponDto {
  id: string;
  code: string;
  discountPercent: number;
  validUntil: string;
  productId: string | null;
  productName: string | null;
  isExpired: boolean;
}

export interface CreateCouponDto {
  discountPercent: number;
  validUntil: string;
  productId: string | null;
}

export interface ProductForCouponDto {
  id: string;
  tourId: string;
  name: string;
  priceInEc: number;
}

export type BundleStatus = 'Draft' | 'Published' | 'Archived';

export interface BundleSummaryDto {
  id: string;
  name: string;
  description: string;
  priceInEc: number;
  status: BundleStatus;
  tourCount: number;
  regularPriceInEc: number;
  savingsInEc: number;
  savingsPercent: number;
}

export interface BundleTourDto {
  productId: string;
  tourId: string;
  name: string;
  priceInEc: number;
}

export interface EligibleBundleTourDto {
  productId: string;
  tourId: string;
  name: string;
  priceInEc: number;
  isAvailable: boolean;
}

export interface BundleDetailsDto {
  bundle: BundleSummaryDto;
  tours: BundleTourDto[];
}

export interface SaveBundleDto {
  name: string;
  description: string;
  priceInEc: number;
  productIds: string[];
}

export interface BundleCatalogFilterDto {
  name: string | null;
  descending: boolean;
  latitude: number | null;
  longitude: number | null;
  radiusInMetres: number | null;
  page: number;
  pageSize: number;
}

export interface BundlePreviewDto {
  bundle: BundleSummaryDto;
  tours: BundleTourDto[];
  ownedTourIds: string[];
  personalizedPriceInEc: number;
  productId: string;
  isPurchased: boolean;
}

export interface PurchasedBundleDto {
  bundleId: string;
  name: string;
  description: string;
  tourCount: number;
  purchasedAt: string;
  priceInEc: number;
  status: BundleStatus;
}

export interface PurchasedBundleTourDto {
  tourId: string;
  name: string;
}

export interface PurchasedBundleDetailsDto {
  bundle: PurchasedBundleDto;
  tours: PurchasedBundleTourDto[];
}

export interface TrialOfferDto {
  tourId: string;
  name: string;
  priceInEc: number;
  freeParts: number;
  durationInDays: number;
}

export interface TrialConversionDto {
  started: number;
  converted: number;
  expired: number;
  active: number;
  conversionRate: number | null;
  averageHoursToPurchase: number | null;
}

export interface TourTrialAnalyticsDto {
  tourId: string;
  name: string;
  conversion: TrialConversionDto;
}

export interface TrialAnalyticsDto {
  overall: TrialConversionDto;
  tours: TourTrialAnalyticsDto[];
}

// tourId is set for a tour and bundleId for a bundle.
export interface ProductEarningsDto {
  productId: string;
  tourId: string | null;
  bundleId: string | null;
  name: string;
  tourSalesInEc: number;
  bundleSalesInEc: number;
  epicSubscriptionsInEc: number;
  totalInEc: number;
}

// averageSaleInEc is null without sales.
export interface EarningsDto {
  totalInEc: number;
  tourSalesInEc: number;
  bundleSalesInEc: number;
  epicSubscriptionsInEc: number;
  saleCount: number;
  averageSaleInEc: number | null;
  products: ProductEarningsDto[];
  trials: TrialAnalyticsDto;
}

export interface PlatformEarningsDto {
  totalInEc: number;
  purchaseCommissionInEc: number;
  rareSubscriptionsInEc: number;
  epicCommissionInEc: number;
  epicWithoutPayoutInEc: number;
}

export type PartnerCampaignStatus = 'Scheduled' | 'Active' | 'Ended';

export interface AuthorPartnerSalesAnalyticsDto {
  soldTourCount: number;
  distinctBuyerCount: number;
  salesInEc: number;
  averageSaleInEc: number;
  commissionInEc: number;
  salesAfterCommissionInEc: number;
  daily: PartnerSalesDayDto[];
}

export interface PartnerSalesDayDto {
  date: string;
  salesInEc: number;
  commissionInEc: number;
}

export interface CreatePartnerCampaignDto {
  name: string;
  startsOn: string;
  endsOn: string;
  commissionPercent: number;
  productIds: string[];
}

export interface PartnerCampaignDto {
  id: string;
  name: string;
  startsOn: string;
  endsOn: string;
  commissionPercent: number;
  status: PartnerCampaignStatus;
  products: PartnerCampaignProductDto[];
}

export interface PartnerCampaignProductDto {
  id: string;
  tourId: string;
  name: string;
  priceInEc: number;
}

export type PartnerCollectionStatus = 'Draft' | 'Published' | 'Withdrawn';

export interface PartnerPerformanceDto {
  soldTourCount: number;
  commissionInEc: number;
  collections: PageResult<PartnerCollectionPerformanceDto>;
}

export interface PartnerCollectionPerformanceDto {
  collectionId: string;
  name: string;
  soldTourCount: number;
  commissionInEc: number;
}

export interface SavePartnerCollectionDto {
  name: string;
  description: string;
}

export interface AddPartnerRecommendationDto {
  productId: string;
  campaignId: string;
}

export interface MovePartnerRecommendationDto {
  direction: 'Up' | 'Down';
}

export interface PartnerCollectionSummaryDto {
  id: string;
  name: string;
  description: string;
  status: PartnerCollectionStatus;
  publicCode: string | null;
  recommendationCount: number;
}

export interface PartnerCollectionDto {
  id: string;
  name: string;
  description: string;
  status: PartnerCollectionStatus;
  publicCode: string | null;
  recommendations: PartnerCollectionRecommendationDto[];
}

export interface PublishedPartnerCollectionDto {
  name: string;
  description: string;
  recommendations: PartnerCollectionRecommendationDto[];
}

export interface PartnerCollectionRecommendationDto {
  productId: string;
  tourId: string;
  name: string;
  priceInEc: number;
}

export interface PartnerOfferDto {
  productId: string;
  tourId: string;
  campaignId: string;
  name: string;
  authorName: string;
  priceInEc: number;
  commissionPercent: number;
  estimatedCommissionInEc: number;
}

export type SubscriptionTier = 'Rare' | 'Epic';

export interface SubscriptionDto {
  tier: SubscriptionTier | null;
  validUntil: string | null;
  renewsAs: SubscriptionTier | null;
  nextChargeAt: string | null;
  nextChargeInEc: number | null;
  failedRenewalAt: string | null;
  rareInEc: number;
  epicInEc: number;
  rareCartDiscountPercent: number;
  renewsAtIfStartedNow: string;
}

export interface SubscribeDto {
  tier: SubscriptionTier;
  seenPriceInEc: number;
}

export interface NextTierDto {
  tier: SubscriptionTier;
}

export interface SubscriptionPricesDto {
  rareInEc: number;
  epicInEc: number;
}
