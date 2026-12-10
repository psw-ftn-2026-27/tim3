using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.TrialAnalytics;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.TrialAnalytics;

public class TrialAnalyticsQueryTests : BaseIntegrationTest
{
    private const string AnalyticsUrl = "/api/payment/trials/analytics";

    public TrialAnalyticsQueryTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task Author_sees_their_tried_tour_and_their_untried_tour_with_a_trial_but_not_tours_of_another_author()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var analytics = await client.GetFromJsonAsync<TrialAnalyticsDto>(AnalyticsUrl, JsonOptions);

        var tourIds = analytics!.Tours.Select(tour => tour.TourId).ToList();
        tourIds.Should().Contain([ProductSeed.OtherAuthorRiverWalk.TourId, ProductSeed.OtherAuthorLakeWalkWithUntriedTrial.TourId]);
        tourIds.Should().NotContain(TrialSeed.ExplorerExpiredTrialOfCityWalkWithoutOffer.TourId);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_authenticated_explorers_can_see_trial_analytics(string? role, HttpStatusCode expected)
    {
        using var client = role is null
            ? Factory.CreateClient()
            : Factory.CreateClientFor(WellKnownUsers.Administrator, role);

        var response = await client.GetAsync(AnalyticsUrl);

        response.StatusCode.Should().Be(expected);
    }
}
