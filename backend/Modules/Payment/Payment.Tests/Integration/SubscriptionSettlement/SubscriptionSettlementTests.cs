using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.SubscriptionSettlement;
using Payment.Domain.Subscriptions;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration.SubscriptionSettlement;

// The settlement has no endpoint: the daily job calls it, and the test host removes the job.
public sealed class SubscriptionSettlementTests : BaseIntegrationTest
{
    public SubscriptionSettlementTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Settling_renews_a_due_subscription_ends_a_cancelled_one_and_leaves_one_without_ec_unpaid()
    {
        var price = SubscriptionPricesSeed.Current.RareInEc;
        using var scope = Factory.Services.CreateScope();
        var settlement = scope.ServiceProvider.GetRequiredService<SubscriptionSettlementService>();

        await settlement.SettleDueAsync();

        using var context = Factory.CreateContext<PaymentDbContext>();
        var subscriptions = await context.Subscriptions.Include(row => row.Periods).ToDictionaryAsync(row => row.Id);
        var renewed = subscriptions[SubscriptionSeed.DueRare.Id];
        renewed.Periods.Should().HaveCount(2);
        renewed.Periods.Max(period => period.Term.StartsAt).Should().Be(SubscriptionSeed.DueRare.Periods.Single().Term.EndsAt);
        var wallet = await context.Wallets.SingleAsync(row => row.Id == SubscriptionSeed.DueRareSubscriberWallet.Id);
        wallet.Balance.Should().Be(SubscriptionSeed.DueRareSubscriberWallet.Balance - price);
        subscriptions[SubscriptionSeed.DueCancelled.Id].Status.Should().Be(SubscriptionStatus.Cancelled);
        subscriptions[SubscriptionSeed.DueWithoutEc.Id].Status.Should().Be(SubscriptionStatus.Unpaid);
        subscriptions[SubscriptionSeed.Rare.Id].Periods.Should().ContainSingle();
    }
}
