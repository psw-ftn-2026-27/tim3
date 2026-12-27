using System.Net;
using System.Net.Http.Json;
using Administration.Core.Analytics;
using Administration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Contracts;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Administration.Tests.Integration.Analytics;

public class AnalyticsQueryTests : BaseIntegrationTest
{
    private const string SalesOfPeriod = "/api/administration/analytics/sales?from=2026-03-11&to=2026-03-20";

    public AnalyticsQueryTests(AdministrationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_sees_revenue_and_sold_tours_of_the_chosen_and_the_previous_period()
    {
        var firstDay = DailySalesStubSeed.FirstDayOfPeriod;
        var lastDay = DailySalesStubSeed.LastDayOfPeriod;
        var previousFirstDay = DailySalesStubSeed.FirstDayOfPreviousPeriod;
        var previousLastDay = DailySalesStubSeed.LastDayOfPreviousPeriod;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(SalesOfPeriod);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var sales = await response.Content.ReadFromJsonAsync<SalesDto>(JsonOptions);
        sales!.RevenueInEc.Value.Should().Be(firstDay.RevenueInEc + lastDay.RevenueInEc);
        sales.RevenueInEc.PreviousValue.Should().Be(previousFirstDay.RevenueInEc + previousLastDay.RevenueInEc);
        sales.RevenueInEc.Parts.Should().Contain(new MetricPartDto(lastDay.Date, lastDay.Date, lastDay.RevenueInEc));
        sales.SoldTours.Value.Should().Be(firstDay.SoldTours + lastDay.SoldTours);
        sales.SoldTours.PreviousValue.Should().Be(previousFirstDay.SoldTours + previousLastDay.SoldTours);
        sales.SoldTours.Parts.Should().Contain(new MetricPartDto(lastDay.Date, lastDay.Date, lastDay.SoldTours));
    }

    [Fact]
    public async Task Club_active_on_two_days_counts_once_in_the_period_and_on_each_of_the_days()
    {
        var firstDay = ClubOutingStubSeed.HikersOnFirstDay.Date;
        var lastDay = ClubOutingStubSeed.HikersOnLastDay.Date;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/administration/analytics/clubs?from=2026-03-11&to=2026-03-20");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var clubs = await response.Content.ReadFromJsonAsync<ClubsDto>(JsonOptions);
        clubs!.ActiveClubs.Value.Should().Be(1);
        clubs.ActiveClubs.PreviousValue.Should().Be(2);
        clubs.ActiveClubs.Parts.Where(part => part.Value > 0).Should().Equal(
            new MetricPartDto(firstDay, firstDay, 1),
            new MetricPartDto(lastDay, lastDay, 1));
    }

    [Fact]
    public async Task Administrator_sees_how_the_tours_purchased_in_the_period_were_started_and_completed_until_now()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/administration/analytics/funnel?from=2026-03-11&to=2026-03-20");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var funnel = await response.Content.ReadFromJsonAsync<FunnelDto>(JsonOptions);
        funnel.Should().Be(new FunnelDto(
            Purchased: 3,
            Started: 2,
            Completed: 1,
            StartedPercent: 200.0 / 3,
            CompletedPercent: 50,
            BiggestLoss: FunnelTransition.StartToCompletion,
            AverageHoursToStart: 72,
            AverageHoursToCompletion: 3));
    }

    // Tours 01-25 have a revenue of 20 to 260 EC, in the order of their names, and only tour 26 has less
    // than 20 EC. From the highest revenue, the second page starts after tour 06.
    [Fact]
    public async Task Administrator_sees_the_second_page_of_the_tours_with_enough_revenue_from_the_highest_one()
    {
        var withEnoughRevenue = TourPerformanceStubSeed.All.Where(tour => tour.Sales.RevenueInEc >= 20).ToList();
        var expected = withEnoughRevenue.Take(5).Reverse().Select(tour => tour.Sales).ToList();
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(
            "/api/administration/analytics/tours?from=2026-03-11&to=2026-03-20&minRevenueInEc=20&page=2");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var tours = await response.Content.ReadFromJsonAsync<PageResult<TourPerformanceDto>>(JsonOptions);
        tours!.TotalCount.Should().Be(withEnoughRevenue.Count);
        tours.Items.Select(tour => new TourSales(tour.TourId, tour.RevenueInEc, tour.SoldTours)).Should().Equal(expected);
        tours.Items.Select(tour => (tour.Name, tour.Status, tour.CompletionPercent)).Should().Equal(
            ("Tour 05", TourStatus.Published, 0),
            ("Tour 04", TourStatus.Published, 100),
            ("Tour 03", TourStatus.Published, null),
            ("Tour 02", TourStatus.Archived, 50),
            ("Tour 01", TourStatus.Published, 25));
    }

    [Fact]
    public async Task Sales_of_a_period_that_starts_after_it_ends_are_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/administration/analytics/sales?from=2026-03-20&to=2026-03-11");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_the_sales()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(SalesOfPeriod);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_see_the_sales()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(SalesOfPeriod);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
