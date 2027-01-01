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
    public async Task The_due_ended_and_epic_subscriptions_are_settled_and_a_running_one_is_not()
    {
        using var scope = Factory.Services.CreateScope();
        var settlement = scope.ServiceProvider.GetRequiredService<SubscriptionSettlementService>();

        var subscriptionIds = await settlement.GetSubscriptionsToSettleAsync();

        subscriptionIds.Should().Contain([SubscriptionSeed.DueRare.Id, SubscriptionSeed.DueCancelled.Id, SubscriptionSeed.DueWithoutEc.Id]);
        subscriptionIds.Should().NotContain(SubscriptionSeed.Rare.Id);
    }

    [Fact]
    public async Task Settling_renews_a_due_subscription_from_the_end_of_its_period()
    {
        var price = SubscriptionPricesSeed.Current.RareInEc;
        using var scope = Factory.Services.CreateScope();
        var settlement = scope.ServiceProvider.GetRequiredService<SubscriptionSettlementService>();

        await settlement.SettleAsync(SubscriptionSeed.DueRare.Id);

        using var context = Factory.CreateContext<PaymentDbContext>();
        var renewed = await context.Subscriptions.Include(row => row.Periods).SingleAsync(row => row.Id == SubscriptionSeed.DueRare.Id);
        renewed.Periods.Should().HaveCount(2);
        renewed.Periods.Max(period => period.Term.StartsAt).Should().Be(SubscriptionSeed.DueRare.Periods.Single().Term.EndsAt);
        var wallet = await context.Wallets.SingleAsync(row => row.Id == SubscriptionSeed.DueRareSubscriberWallet.Id);
        wallet.Balance.Should().Be(SubscriptionSeed.DueRareSubscriberWallet.Balance - price);
    }

    [Fact]
    public async Task Settling_ends_a_cancelled_subscription_without_a_charge()
    {
        using var scope = Factory.Services.CreateScope();
        var settlement = scope.ServiceProvider.GetRequiredService<SubscriptionSettlementService>();

        await settlement.SettleAsync(SubscriptionSeed.DueCancelled.Id);

        using var context = Factory.CreateContext<PaymentDbContext>();
        var subscription = await context.Subscriptions.Include(row => row.Periods).SingleAsync(row => row.Id == SubscriptionSeed.DueCancelled.Id);
        subscription.Status.Should().Be(SubscriptionStatus.Cancelled);
        subscription.Periods.Should().ContainSingle();
    }

    [Fact]
    public async Task Settling_leaves_a_subscription_without_enough_ec_unpaid()
    {
        using var scope = Factory.Services.CreateScope();
        var settlement = scope.ServiceProvider.GetRequiredService<SubscriptionSettlementService>();

        await settlement.SettleAsync(SubscriptionSeed.DueWithoutEc.Id);

        using var context = Factory.CreateContext<PaymentDbContext>();
        var subscription = await context.Subscriptions.SingleAsync(row => row.Id == SubscriptionSeed.DueWithoutEc.Id);
        subscription.Status.Should().Be(SubscriptionStatus.Unpaid);
    }

    [Fact]
    public async Task Settling_pays_out_an_ended_epic_month_before_renewing_and_a_walk_after_the_month_does_not_take_part()
    {
        Factory.Reseed<DbContext>([.. CheckoutTourSeed.All, .. EpicPayoutSeed.Runs]);
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. EpicPayoutSeed.All]);
        var month = EpicPayoutSeed.Epic.Periods.Single();
        using var scope = Factory.Services.CreateScope();
        var settlement = scope.ServiceProvider.GetRequiredService<SubscriptionSettlementService>();

        await settlement.SettleAsync(EpicPayoutSeed.Epic.Id);

        using var context = Factory.CreateContext<PaymentDbContext>();
        var payout = await context.SubscriptionPayouts.SingleAsync(row => row.SubscriptionId == EpicPayoutSeed.Epic.Id);
        payout.PeriodStartsAt.Should().Be(month.Term.StartsAt);
        payout.Shares.Should().BeEmpty();
        payout.PlatformShareInEc.Should().Be(month.PaidInEc);
        var subscription = await context.Subscriptions.Include(row => row.Periods).SingleAsync(row => row.Id == EpicPayoutSeed.Epic.Id);
        subscription.Periods.Should().HaveCount(2);
        subscription.Periods.Single(period => period.Id == month.Id).PaidOutAt.Should().NotBeNull();
        (await context.Wallets.AnyAsync(row => row.UserId == ProductSeed.CityWalk.AuthorId)).Should().BeFalse();
    }
}
