using Administration.Core.Analytics;
using Exploration.Contracts;
using FluentAssertions;
using Payment.Contracts;
using Xunit;

namespace Administration.Tests.Unit;

public class FunnelTests
{
    private static readonly DateTime PurchasedAt = new(2026, 3, 11, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Tour_started_on_a_trial_before_the_purchase_counts_as_started_but_not_in_the_average_time_to_start()
    {
        var onTrial = Purchase();
        var afterPurchase = Purchase();

        var funnel = new Funnel(
            [onTrial, afterPurchase],
            [Started(onTrial, PurchasedAt.AddHours(-10)), Started(afterPurchase, PurchasedAt.AddHours(4))]);

        funnel.Started.Should().Be(2);
        funnel.AverageHoursToStart.Should().Be(4);
    }

    [Fact]
    public void Time_to_completion_is_measured_within_the_completed_run_and_not_from_the_first_start()
    {
        var purchase = Purchase();
        var completedRunStart = PurchasedAt.AddDays(3);
        var times = new TourRunTimes(
            purchase.BuyerId, purchase.TourId, PurchasedAt.AddHours(1), completedRunStart, completedRunStart.AddHours(2));

        var funnel = new Funnel([purchase], [times]);

        funnel.AverageHoursToCompletion.Should().Be(2);
    }

    [Theory]
    [InlineData(10, 4, 3, 40, 75, FunnelTransition.PurchaseToStart)]
    [InlineData(10, 8, 2, 80, 25, FunnelTransition.StartToCompletion)]
    public void Percentage_is_a_share_of_the_previous_step_and_the_lowest_one_is_the_biggest_loss(
        int purchased, int started, int completed,
        double startedPercent, double completedPercent, FunnelTransition biggestLoss)
    {
        var funnel = CreateFunnel(purchased, started, completed);

        funnel.StartedPercent.Should().Be(startedPercent);
        funnel.CompletedPercent.Should().Be(completedPercent);
        funnel.BiggestLoss.Should().Be(biggestLoss);
    }

    [Fact]
    public void Earlier_transition_is_the_biggest_loss_when_the_percentages_are_equal()
    {
        var funnel = CreateFunnel(purchased: 4, started: 2, completed: 1);

        funnel.BiggestLoss.Should().Be(FunnelTransition.PurchaseToStart);
    }

    [Fact]
    public void There_is_no_biggest_loss_when_every_purchased_tour_is_completed()
    {
        var funnel = CreateFunnel(purchased: 2, started: 2, completed: 2);

        funnel.BiggestLoss.Should().BeNull();
    }

    [Fact]
    public void Completion_percentage_and_average_times_do_not_exist_when_no_purchased_tour_was_started()
    {
        var funnel = CreateFunnel(purchased: 2, started: 0, completed: 0);

        funnel.CompletedPercent.Should().BeNull();
        funnel.AverageHoursToStart.Should().BeNull();
        funnel.AverageHoursToCompletion.Should().BeNull();
    }

    private static Funnel CreateFunnel(int purchased, int started, int completed)
    {
        var purchases = Enumerable.Range(0, purchased).Select(_ => Purchase()).ToList();
        var runTimes = purchases
            .Select((purchase, index) => index < completed ? Completed(purchase)
                : index < started ? Started(purchase, PurchasedAt.AddHours(1))
                : NeverStarted(purchase))
            .ToList();

        return new Funnel(purchases, runTimes);
    }

    private static TourPurchase Purchase()
    {
        return new TourPurchase(Guid.NewGuid(), Guid.NewGuid(), PurchasedAt);
    }

    private static TourRunTimes NeverStarted(TourPurchase purchase)
    {
        return new TourRunTimes(purchase.BuyerId, purchase.TourId, null, null, null);
    }

    private static TourRunTimes Started(TourPurchase purchase, DateTime startedAt)
    {
        return new TourRunTimes(purchase.BuyerId, purchase.TourId, startedAt, null, null);
    }

    private static TourRunTimes Completed(TourPurchase purchase)
    {
        return new TourRunTimes(
            purchase.BuyerId, purchase.TourId, PurchasedAt.AddHours(1), PurchasedAt.AddHours(1), PurchasedAt.AddHours(3));
    }
}
