using Exploration.Domain.AudioGuides;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.AudioGuides;

public class AudioGuideTests
{
    private static Tour CreatePublishedTour()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Tura", new string('o', 100), TourDifficulty.Easy, ["grad"], new GroupSize(1, 5));
        tour.AddTransportTime(TransportMode.Walking, 30);
        tour.DefineKeyPoints(
        [
            new KeyPoint("Prva tačka", "Opis tačke.", "/api/media/images/prva.png", new GeoLocation(45.2500, 19.8500), null, true),
            new KeyPoint("Druga tačka", "Opis tačke.", "/api/media/images/druga.png", new GeoLocation(45.2510, 19.8510), null, false)
        ], new TourLength(1, false));
        tour.Publish(TourPrice.Free());
        return tour;
    }

    [Fact]
    public void Recording_a_key_point_that_already_has_one_replaces_it()
    {
        var keyPointId = Guid.NewGuid();
        var audioGuide = new AudioGuide(Guid.NewGuid());
        audioGuide.Record(keyPointId, "https://example.com/audio/old.mp3", "Stari tekst.");

        audioGuide.Record(keyPointId, "https://example.com/audio/new.mp3", "Novi tekst.");

        audioGuide.Recordings.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { KeyPointId = keyPointId, AudioAddress = "https://example.com/audio/new.mp3", Transcript = "Novi tekst." });
    }

    [Theory]
    [InlineData("", "Tekst onoga što se čuje.")]
    [InlineData("   ", "Tekst onoga što se čuje.")]
    [InlineData("https://example.com/audio/point.mp3", "")]
    [InlineData("https://example.com/audio/point.mp3", "   ")]
    public void Recording_without_an_audio_address_or_a_transcript_cannot_be_made(string audioAddress, string transcript)
    {
        var audioGuide = new AudioGuide(Guid.NewGuid());

        var recording = () => audioGuide.Record(Guid.NewGuid(), audioAddress, transcript);

        recording.Should().Throw<DomainException>();
    }

    [Fact]
    public void Recording_of_a_published_audio_guide_cannot_be_removed()
    {
        var tour = CreatePublishedTour();
        var audioGuide = new AudioGuide(tour.Id);
        audioGuide.Record(tour.KeyPoints[0].Id, "https://example.com/audio/first.mp3", "Prvi tekst.");
        audioGuide.Record(tour.KeyPoints[1].Id, "https://example.com/audio/second.mp3", "Drugi tekst.");
        new AudioGuidePolicy().Publish(tour, audioGuide);

        var removal = () => audioGuide.RemoveRecording(tour.KeyPoints[0].Id);

        removal.Should().Throw<DomainException>();
    }
}
