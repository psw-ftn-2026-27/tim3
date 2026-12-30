using Payment.Domain.Subscriptions;

namespace Payment.Tests.Integration.Seeds;

// In the database the starting prices come from a migration, but Reseed empties every table.
internal static class SubscriptionPricesSeed
{
    public static readonly SubscriptionPrices Current = new(50, 150);

    public static object[] All => [Current];
}
