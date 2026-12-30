using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Exploration.Application.VisitPlanning;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Weather.Contracts;
using Xunit;

namespace Exploration.Tests.Integration.VisitPlanning;

public class VisitPlanningQueryTests : BaseIntegrationTest
{
    private readonly List<HourlyForecast> _hours = ClearHoursFromNow();

    public VisitPlanningQueryTests(ExplorationApiFactory factory) : base(factory)
    {
        Factory.Weather.Forecasts(_hours);
    }

    [Fact]
    public async Task Tourist_without_a_purchase_sees_an_unfavourable_slot_because_of_a_storm_and_nothing_about_the_hidden_start()
    {
        var tour = TourSeed.PublishedLakesWithHiddenStart;
        var start = tour.KeyPoints.Single(keyPoint => keyPoint.Order == 1);
        _hours[25] = _hours[25] with { Condition = WeatherCondition.Thunderstorm };
        using var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var body = await client.GetStringAsync(AssessmentUrl(tour.Id, TransportMode.Walking, _hours[24]));

        var result = JsonSerializer.Deserialize<AssessmentResultDto>(body, JsonOptions)!;
        result.Status.Should().Be(AssessmentStatus.Assessed);
        result.Assessment!.Rating.Should().Be(SlotRating.Unfavourable);
        result.Assessment.Reasons.Should().Equal(new AssessmentReasonDto(
            AssessmentReasonKind.Thunderstorm, _hours[25].Time.DateTime, _hours[26].Time.DateTime));
        result.Assessment.Hours.Select(hour => hour.Time).Should().Equal(_hours[24].Time.DateTime, _hours[25].Time.DateTime);
        result.Assessment.Source.Should().Be(FakeWeatherApi.Source);
        result.Assessment.RetrievedAt.Should().Be(FakeWeatherApi.RetrievedAt);
        Factory.Weather.LastAsked.Should().Be((start.Location.Latitude, start.Location.Longitude));
        body.Should().NotContain(start.Name)
            .And.NotContain(start.Location.Latitude.ToString(CultureInfo.InvariantCulture))
            .And.NotContain(start.Location.Longitude.ToString(CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task Cyclist_sees_an_unfavourable_slot_because_of_heavy_rain_and_is_told_to_bring_a_raincoat()
    {
        _hours[24] = _hours[24] with { PrecipitationMillimetres = 5, Condition = WeatherCondition.Rain };
        using var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var result = await client.GetFromJsonAsync<AssessmentResultDto>(
            AssessmentUrl(TourSeed.PublishedVineyards.Id, TransportMode.Bicycle, _hours[24]), JsonOptions);

        result!.Assessment!.Rating.Should().Be(SlotRating.Unfavourable);
        var item = result.Assessment.PackingItems.Should().ContainSingle().Subject;
        item.Kind.Should().Be(PackingItemKind.Raincoat);
        item.Reasons.Should().Equal(
            new PackingReasonDto(PackingReasonKind.Rain, _hours[24].Time.DateTime, _hours[25].Time.DateTime),
            new PackingReasonDto(PackingReasonKind.BicycleTour, null, null));
    }

    [Fact]
    public async Task Buyer_sees_the_assessment_of_an_archived_tour()
    {
        var purchase = TourPurchaseTokenSeed.ArchivedFreeTourForSecondExplorer;
        using var client = Factory.CreateClientFor(purchase.BuyerId, "explorer");

        var result = await client.GetFromJsonAsync<AssessmentResultDto>(
            AssessmentUrl(TourSeed.ArchivedHomesteads.Id, TransportMode.Car, _hours[24]), JsonOptions);

        result!.Status.Should().Be(AssessmentStatus.Assessed);
    }

    [Fact]
    public async Task Tourist_without_a_purchase_does_not_find_an_archived_tour_to_assess()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync(
            AssessmentUrl(TourSeed.ArchivedHomesteads.Id, TransportMode.Car, _hours[24]));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Author_does_not_find_their_own_draft_to_assess()
    {
        var draft = TourSeed.PublishableRiverside;
        using var client = Factory.CreateClientFor(draft.AuthorId, "explorer");

        var response = await client.GetAsync(AssessmentUrl(draft.Id, TransportMode.Walking, _hours[24]));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Slot_the_forecast_covers_only_partly_has_no_assessment()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var result = await client.GetFromJsonAsync<AssessmentResultDto>(
            AssessmentUrl(TourSeed.PublishedLakesWithHiddenStart.Id, TransportMode.Walking, _hours[^1]), JsonOptions);

        result.Should().Be(new AssessmentResultDto(AssessmentStatus.PartlyCovered, null));
    }

    [Fact]
    public async Task Assessment_cannot_be_given_while_the_forecast_is_unavailable()
    {
        Factory.Weather.IsUnavailable();
        using var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync(
            AssessmentUrl(TourSeed.PublishedLakesWithHiddenStart.Id, TransportMode.Walking, _hours[24]));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Anonymous_user_does_not_get_an_assessment()
    {
        using var client = Factory.CreateClient();

        var response = await client.GetAsync(
            AssessmentUrl(TourSeed.PublishedLakesWithHiddenStart.Id, TransportMode.Walking, _hours[24]));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // Only a tour published before key points were required can be without them.
    [Fact]
    public async Task Tour_without_key_points_is_not_assessed_because_it_has_no_start()
    {
        var tour = TourSeed.PublishedLakesWithHiddenStart;
        using (var arrangeContext = Factory.CreateContext<ExplorationDbContext>())
        {
            var stored = arrangeContext.Tours.Single(stored => stored.Id == tour.Id);
            arrangeContext.RemoveRange(stored.KeyPoints);
            await arrangeContext.SaveChangesAsync();
        }
        using var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync(AssessmentUrl(tour.Id, TransportMode.Walking, _hours[24]));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // The hour at index 24 is the current hour tomorrow, by the local time of the tour's place.
    private static List<HourlyForecast> ClearHoursFromNow()
    {
        var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(2));
        var currentHour = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, 0, 0, now.Offset);
        return Enumerable.Range(0, 168)
            .Select(index => new HourlyForecast(currentHour.AddHours(index), 20, 0, 10, WeatherCondition.Clear))
            .ToList();
    }

    private static string AssessmentUrl(Guid tourId, TransportMode transport, HourlyForecast departure)
    {
        return $"/api/exploration/tours/{tourId}/slot-assessment?transport={transport}&departure={departure.Time.DateTime:s}";
    }
}
