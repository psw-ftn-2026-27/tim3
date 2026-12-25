using System.Net;
using System.Net.Http.Json;
using Administration.Core.Analytics;
using Administration.Tests.Integration.Seeds;
using FluentAssertions;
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
