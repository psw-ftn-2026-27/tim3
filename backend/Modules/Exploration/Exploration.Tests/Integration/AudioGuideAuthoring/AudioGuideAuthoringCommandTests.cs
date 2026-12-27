using System.Net;
using System.Net.Http.Json;
using Exploration.Application.AudioGuideAuthoring;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.AudioGuideAuthoring;

public class AudioGuideAuthoringCommandTests : BaseIntegrationTest
{
    private static readonly RecordKeyPointDto Input = new("https://example.com/audio/podrum.mp3", "Dobro došli u porodični podrum, prvu stanicu ture.");

    public AudioGuideAuthoringCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_records_the_first_recording_and_the_audio_guide_comes_into_being_with_it()
    {
        var tour = TourSeed.PublishedVineyards;
        var keyPoint = tour.KeyPoints[0];
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var audioGuideCountBefore = arrangeContext.AudioGuides.Count();

        var response = await client.PutAsJsonAsync(RecordingUrl(tour.Id, keyPoint.Id), Input);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.AudioGuides.Count().Should().Be(audioGuideCountBefore + 1);
        var stored = assertContext.AudioGuides.Single(audioGuide => audioGuide.TourId == tour.Id);
        stored.IsPublished.Should().BeFalse();
        stored.Recordings.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { KeyPointId = keyPoint.Id, Input.AudioAddress, Input.Transcript });
    }

    [Fact]
    public async Task Author_publishes_the_audio_guide_when_every_key_point_has_a_recording()
    {
        var audioGuide = AudioGuideSeed.MonasteriesWithEveryKeyPointRecorded;
        var client = Factory.CreateClientFor(TourSeed.PublishedMonasteries.AuthorId, "explorer");

        var response = await client.PostAsync(PublishUrl(audioGuide.TourId), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.AudioGuides.Single(row => row.Id == audioGuide.Id);
        stored.IsPublished.Should().BeTrue();
        stored.PublishedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Explorer_cannot_record_for_another_authors_tour_and_no_audio_guide_comes_into_being()
    {
        var tour = TourSeed.PublishedVineyards;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var audioGuideCountBefore = arrangeContext.AudioGuides.Count();

        var response = await client.PutAsJsonAsync(RecordingUrl(tour.Id, tour.KeyPoints[0].Id), Input);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.AudioGuides.Count().Should().Be(audioGuideCountBefore);
        assertContext.AudioGuides.Should().NotContain(audioGuide => audioGuide.TourId == tour.Id);
    }

    [Fact]
    public async Task Author_removes_a_recording_of_an_unpublished_audio_guide()
    {
        var audioGuide = AudioGuideSeed.OldTownWithFirstAndLastKeyPointRecorded;
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var response = await client.DeleteAsync(RecordingUrl(tour.Id, tour.KeyPoints[0].Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.AudioGuides.Single(row => row.Id == audioGuide.Id);
        stored.Recordings.Should().ContainSingle()
            .Which.KeyPointId.Should().Be(tour.KeyPoints[2].Id);
    }

    [Fact]
    public async Task Author_cannot_remove_a_recording_of_a_published_audio_guide()
    {
        var audioGuide = AudioGuideSeed.PublishedOnTheStrand;
        var tour = TourSeed.PublishedFreeStrand;
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var response = await client.DeleteAsync(RecordingUrl(tour.Id, tour.KeyPoints[0].Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.AudioGuides.Single(row => row.Id == audioGuide.Id);
        stored.Recordings.Should().HaveCount(audioGuide.Recordings.Count);
    }

    [Fact]
    public async Task Explorer_cannot_remove_a_recording_of_another_authors_tour()
    {
        var audioGuide = AudioGuideSeed.OldTownWithFirstAndLastKeyPointRecorded;
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.DeleteAsync(RecordingUrl(tour.Id, tour.KeyPoints[0].Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.AudioGuides.Single(row => row.Id == audioGuide.Id);
        stored.Recordings.Should().HaveCount(audioGuide.Recordings.Count);
    }

    [Fact]
    public async Task Author_cannot_publish_an_audio_guide_while_a_key_point_has_no_recording()
    {
        var audioGuide = AudioGuideSeed.OldTownWithFirstAndLastKeyPointRecorded;
        var client = Factory.CreateClientFor(TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.AuthorId, "explorer");

        var response = await client.PostAsync(PublishUrl(audioGuide.TourId), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.AudioGuides.Single(row => row.Id == audioGuide.Id).IsPublished.Should().BeFalse();
    }

    [Fact]
    public async Task Explorer_cannot_publish_the_audio_guide_of_another_authors_tour()
    {
        var audioGuide = AudioGuideSeed.MonasteriesWithEveryKeyPointRecorded;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync(PublishUrl(audioGuide.TourId), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.AudioGuides.Single(row => row.Id == audioGuide.Id).IsPublished.Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_record_a_key_point()
    {
        var tour = TourSeed.PublishedVineyards;
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(RecordingUrl(tour.Id, tour.KeyPoints[0].Id), Input);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_record_a_key_point()
    {
        var tour = TourSeed.PublishedVineyards;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(RecordingUrl(tour.Id, tour.KeyPoints[0].Id), Input);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_remove_a_recording()
    {
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync(RecordingUrl(tour.Id, tour.KeyPoints[0].Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_remove_a_recording()
    {
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync(RecordingUrl(tour.Id, tour.KeyPoints[0].Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_publish_an_audio_guide()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(PublishUrl(TourSeed.PublishedMonasteries.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_publish_an_audio_guide()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(PublishUrl(TourSeed.PublishedMonasteries.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static string RecordingUrl(Guid tourId, Guid keyPointId) =>
        $"/api/exploration/tours/{tourId}/audio-guide/recordings/{keyPointId}";

    private static string PublishUrl(Guid tourId) => $"/api/exploration/tours/{tourId}/audio-guide/publish";
}
