using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.TourSubscription;
using Payment.Domain.Subscriptions;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration.TourSubscription;

public sealed class TourSubscriptionQueryTests : BaseIntegrationTest
{
    public TourSubscriptionQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task A_subscriber_sees_their_tier_the_end_of_the_period_and_both_prices()
    {
        var subscription = SubscriptionSeed.Rare;
        var prices = SubscriptionPricesSeed.Current;
        using var client = Factory.CreateClientFor(subscription.BuyerId, "explorer");

        var dto = await client.GetFromJsonAsync<SubscriptionDto>("/api/payment/subscription", JsonOptions);

        dto!.Tier.Should().Be(SubscriptionTier.Rare);
        dto.ValidUntil.Should().Be(subscription.Periods.Single().Term.EndsAt);
        (dto.RareInEc, dto.EpicInEc, dto.RareCartDiscountPercent).Should().Be((prices.RareInEc, prices.EpicInEc, 30));
    }

    [Fact]
    public async Task A_subscriber_who_switches_to_epic_sees_the_next_tier_and_the_date_and_amount_of_the_next_charge()
    {
        var subscription = SubscriptionSeed.RareSwitchingToEpic;
        using var client = Factory.CreateClientFor(subscription.BuyerId, "explorer");

        var dto = await client.GetFromJsonAsync<SubscriptionDto>("/api/payment/subscription", JsonOptions);

        dto!.Tier.Should().Be(SubscriptionTier.Rare);
        dto.RenewsAs.Should().Be(SubscriptionTier.Epic);
        dto.NextChargeAt.Should().Be(subscription.Periods.Single().Term.EndsAt);
        dto.NextChargeInEc.Should().Be(SubscriptionPricesSeed.Current.EpicInEc);
    }
}
