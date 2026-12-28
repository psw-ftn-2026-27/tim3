using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Exploration.Application.AudioGuides;
using Exploration.Application.TourExecuting;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourExecuting;

public class TourExecutingQueryTests : BaseIntegrationTest
{
    private const string ActiveTourUrl = "/api/exploration/tour-executions/active";
    private const string ExecutionUrl = "/api/exploration/tour-executions";

    public TourExecutingQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Active_tour_shows_its_first_key_point_as_the_next_one_without_its_secret()
    {
        var execution = TourExecutionSeed.ThirdExplorerActiveOnTheOldTown;
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        var firstKeyPoint = tour.KeyPoints.Single(keyPoint => keyPoint.Order == 1);
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var body = await client.GetStringAsync(ActiveTourUrl);

        var activeTour = JsonSerializer.Deserialize<ActiveTourDto>(body, JsonOptions);
        activeTour.Should().BeEquivalentTo(new ActiveTourDto(execution.Id, tour.Id, tour.Name, [], new NextKeyPointDto(
            firstKeyPoint.Name, new GeoLocationDto(firstKeyPoint.Location.Latitude, firstKeyPoint.Location.Longitude)), true));
        Regex.Unescape(body).Should().NotContain(firstKeyPoint.Secret);
    }

    [Fact]
    public async Task Active_tour_reveals_the_secrets_of_reached_key_points_only_and_shows_the_next_one_without_its_secret()
    {
        var execution = TourExecutionSeed.EighthExplorerActiveOnTheOldTownPastTheMainSquare;
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        var reached = tour.KeyPoints.Single(keyPoint => keyPoint.Order == 1);
        var next = tour.KeyPoints.Single(keyPoint => keyPoint.Order == 2);
        var last = tour.KeyPoints.Single(keyPoint => keyPoint.Order == 3);
        var client = Factory.CreateClientFor(WellKnownUsers.EighthExplorer, "explorer");

        var body = await client.GetStringAsync(ActiveTourUrl);

        var activeTour = JsonSerializer.Deserialize<ActiveTourDto>(body, JsonOptions)!;
        activeTour.ExecutionId.Should().Be(execution.Id);
        activeTour.ReachedKeyPoints.Should().ContainSingle();
        activeTour.ReachedKeyPoints[0].Name.Should().Be(reached.Name);
        activeTour.ReachedKeyPoints[0].Secret.Should().Be(reached.Secret);
        activeTour.ReachedKeyPoints[0].ReachedAt.Should().BeCloseTo(execution.Completions[0].ReachedAt, TimeSpan.FromMilliseconds(1));
        activeTour.NextKeyPoint.Should().BeEquivalentTo(new NextKeyPointDto(
            next.Name, new GeoLocationDto(next.Location.Latitude, next.Location.Longitude)));
        Regex.Unescape(body).Should().NotContain(next.Secret).And.NotContain(last.Secret);
    }

    [Fact]
    public async Task Active_tour_on_a_trial_shows_the_next_key_point_past_the_free_ones_as_locked()
    {
        var execution = TourExecutionSeed.NinthExplorerOnTrialPastTheFreeKeyPointsOfLiman;
        var third = TourSeed.PublishedPaidLiman.KeyPoints.Single(keyPoint => keyPoint.Order == 3);
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");

        var activeTour = await client.GetFromJsonAsync<ActiveTourDto>(ActiveTourUrl, JsonOptions);

        activeTour!.ExecutionId.Should().Be(execution.Id);
        activeTour.IsPurchased.Should().BeFalse();
        activeTour.NextKeyPoint.Should().BeEquivalentTo(new NextKeyPointDto(
            third.Name, new GeoLocationDto(third.Location.Latitude, third.Location.Longitude), true));
    }

    [Fact]
    public async Task Tourist_on_a_tour_with_a_published_audio_guide_hears_reached_key_points_and_only_learns_that_the_next_one_has_a_recording()
    {
        var tour = TourSeed.PublishedFreeStrand;
        var reached = tour.KeyPoints.Single(keyPoint => keyPoint.Order == 1);
        var next = tour.KeyPoints.Single(keyPoint => keyPoint.Order == 2);
        var reachedRecording = AudioGuideSeed.PublishedOnTheStrand.Recordings.Single(recording => recording.KeyPointId == reached.Id);
        var nextRecording = AudioGuideSeed.PublishedOnTheStrand.Recordings.Single(recording => recording.KeyPointId == next.Id);
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristOnTheStrandId, "explorer");

        var body = await client.GetStringAsync(ActiveTourUrl);

        var activeTour = JsonSerializer.Deserialize<ActiveTourDto>(body, JsonOptions)!;
        activeTour.ExecutionId.Should().Be(TourExecutionSeed.TouristActiveOnTheStrandPastTheBridge.Id);
        activeTour.ReachedKeyPoints.Should().ContainSingle().Which.Recording.Should().Be(
            new AudioRecordingDto(reachedRecording.AudioAddress, reachedRecording.Transcript));
        activeTour.NextKeyPoint!.HasRecording.Should().BeTrue();
        Regex.Unescape(body).Should().NotContain(nextRecording.AudioAddress).And.NotContain(nextRecording.Transcript);
    }

    [Fact]
    public async Task Tourist_on_a_tour_whose_audio_guide_is_not_published_sees_neither_recordings_nor_marks()
    {
        var recordings = AudioGuideSeed.MonasteriesWithEveryKeyPointRecorded.Recordings;
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristOnTheMonasteriesId, "explorer");

        var body = await client.GetStringAsync(ActiveTourUrl);

        var activeTour = JsonSerializer.Deserialize<ActiveTourDto>(body, JsonOptions)!;
        activeTour.ExecutionId.Should().Be(TourExecutionSeed.TouristActiveOnTheMonasteriesPastKrusedol.Id);
        activeTour.ReachedKeyPoints.Should().ContainSingle().Which.Recording.Should().BeNull();
        activeTour.NextKeyPoint!.HasRecording.Should().BeFalse();
        Regex.Unescape(body).Should().NotContainAny(recordings.Select(recording => recording.AudioAddress));
    }

    [Fact]
    public async Task Tourist_without_an_active_tour_sees_none()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(ActiveTourUrl);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_an_active_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(ActiveTourUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_an_active_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(ActiveTourUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_sees_their_completed_tour_with_the_secrets_of_all_key_points()
    {
        var execution = TourExecutionSeed.SixthExplorerCompletedTheOldTown;
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var completed = await client.GetFromJsonAsync<TourExecutionDto>($"{ExecutionUrl}/{execution.Id}", JsonOptions);

        completed!.TourName.Should().Be(tour.Name);
        completed.Status.Should().Be(TourExecutionStatus.Completed);
        completed.EndedAt.Should().BeCloseTo(execution.EndedAt!.Value, TimeSpan.FromMilliseconds(1));
        completed.ReachedKeyPoints.Select(keyPoint => (keyPoint.Name, keyPoint.Secret)).Should().Equal(
            tour.KeyPoints.OrderBy(keyPoint => keyPoint.Order).Select(keyPoint => (keyPoint.Name, keyPoint.Secret)));
    }

    [Fact]
    public async Task Tourist_who_completed_a_tour_with_a_published_audio_guide_gets_the_recording_of_the_last_key_point()
    {
        var execution = TourExecutionSeed.TouristCompletedTheStrand;
        var last = TourSeed.PublishedFreeStrand.KeyPoints.Single(keyPoint => keyPoint.Order == 2);
        var lastRecording = AudioGuideSeed.PublishedOnTheStrand.Recordings.Single(recording => recording.KeyPointId == last.Id);
        var client = Factory.CreateClientFor(TourExecutionSeed.TouristOnTheStrandId, "explorer");

        var completed = await client.GetFromJsonAsync<TourExecutionDto>($"{ExecutionUrl}/{execution.Id}", JsonOptions);

        completed!.ReachedKeyPoints.Should().HaveCount(2);
        completed.ReachedKeyPoints.Last().Recording.Should().Be(
            new AudioRecordingDto(lastRecording.AudioAddress, lastRecording.Transcript));
    }

    [Fact]
    public async Task Tourist_who_completed_a_tour_whose_audio_guide_is_not_published_gets_no_recordings()
    {
        var execution = TourExecutionSeed.SixthExplorerCompletedTheOldTown;
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var completed = await client.GetFromJsonAsync<TourExecutionDto>($"{ExecutionUrl}/{execution.Id}", JsonOptions);

        completed!.ReachedKeyPoints.Should().NotBeEmpty().And.OnlyContain(keyPoint => keyPoint.Recording == null);
    }

    [Fact]
    public async Task Tourist_cannot_see_another_tourists_tour_execution()
    {
        var execution = TourExecutionSeed.SixthExplorerCompletedTheOldTown;
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync($"{ExecutionUrl}/{execution.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Tourist_cannot_see_a_tour_execution_that_does_not_exist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var response = await client.GetAsync($"{ExecutionUrl}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_a_tour_execution()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"{ExecutionUrl}/{TourExecutionSeed.SixthExplorerCompletedTheOldTown.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_a_tour_execution()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"{ExecutionUrl}/{TourExecutionSeed.SixthExplorerCompletedTheOldTown.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
