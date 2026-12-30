namespace Payment.Tests.Integration.Seeds;

internal static class PaymentSeed
{
    public static object[] All => [.. WalletSeed.All, .. ProductSeed.All, .. ShoppingCartSeed.All, .. TourPurchaseTokenSeed.All, .. GiftCardSeed.All, .. CouponSeed.All, .. TrialSeed.All, .. SubscriptionPricesSeed.All, .. SubscriptionSeed.All];
}
