using System.Net.Http.Json;
using Exploration.Application.AudioGuideAuthoring;
using Exploration.Application.AudioGuides;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Integration.AudioGuideAuthoring;

public class AudioGuideAuthoringQueryTests : BaseIntegrationTest
{
    public AudioGuideAuthoringQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_sees_the_key_points_of_their_tour_in_order_with_their_recordings_and_the_status_of_the_audio_guide()
    {
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        var audioGuide = AudioGuideSeed.OldTownWithFirstAndLastKeyPointRecorded;
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");
        var expectedKeyPoints = tour.KeyPoints.Select(keyPoint => new AudioGuideKeyPointDto(
            keyPoint.Id,
            keyPoint.Order,
            keyPoint.Name,
            audioGuide.Recordings
                .Where(recording => recording.KeyPointId == keyPoint.Id)
                .Select(recording => new AudioRecordingDto(recording.AudioAddress, recording.Transcript))
                .SingleOrDefault()));

        var result = await client.GetFromJsonAsync<AudioGuideDto>($"/api/exploration/tours/{tour.Id}/audio-guide", JsonOptions);

        result!.IsPublished.Should().Be(audioGuide.IsPublished);
        result.KeyPoints.Should().BeEquivalentTo(expectedKeyPoints, options => options.WithStrictOrdering());
    }
}
