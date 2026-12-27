using Exploration.Domain.AudioGuides;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.AudioGuides;

public class AudioGuidePolicyTests
{
    private static Tour CreateDraftTour()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Tura", new string('o', 100), TourDifficulty.Easy, ["grad"], new GroupSize(1, 5));
        tour.AddTransportTime(TransportMode.Walking, 30);
        tour.DefineKeyPoints(
        [
            new KeyPoint("Prva tačka", "Opis tačke.", "/api/media/images/prva.png", new GeoLocation(45.2500, 19.8500), null, true),
            new KeyPoint("Druga tačka", "Opis tačke.", "/api/media/images/druga.png", new GeoLocation(45.2510, 19.8510), null, false)
        ], new TourLength(1, false));
        return tour;
    }

    private static Tour CreatePublishedTour()
    {
        var tour = CreateDraftTour();
        tour.Publish(TourPrice.Free());
        return tour;
    }

    private static void Record(Tour tour, AudioGuide audioGuide, Guid keyPointId) =>
        new AudioGuidePolicy().Record(tour, audioGuide, keyPointId, "https://example.com/audio/point.mp3", "Tekst onoga što se čuje.");

    [Fact]
    public void Recording_is_not_made_for_a_draft_tour()
    {
        var tour = CreateDraftTour();
        var audioGuide = new AudioGuide(tour.Id);

        var recording = () => Record(tour, audioGuide, tour.KeyPoints[0].Id);

        recording.Should().Throw<DomainException>();
    }

    [Fact]
    public void Recording_is_not_made_for_an_archived_tour()
    {
        var tour = CreatePublishedTour();
        tour.Archive();
        var audioGuide = new AudioGuide(tour.Id);

        var recording = () => Record(tour, audioGuide, tour.KeyPoints[0].Id);

        recording.Should().Throw<DomainException>();
    }

    [Fact]
    public void Recording_is_not_made_for_a_key_point_of_another_tour()
    {
        var tour = CreatePublishedTour();
        var otherTour = CreatePublishedTour();
        var audioGuide = new AudioGuide(tour.Id);

        var recording = () => Record(tour, audioGuide, otherTour.KeyPoints[0].Id);

        recording.Should().Throw<DomainException>();
    }

    [Fact]
    public void Recording_is_not_removed_for_an_archived_tour()
    {
        var tour = CreatePublishedTour();
        var audioGuide = new AudioGuide(tour.Id);
        Record(tour, audioGuide, tour.KeyPoints[0].Id);
        tour.Archive();

        var removing = () => new AudioGuidePolicy().RemoveRecording(tour, audioGuide, tour.KeyPoints[0].Id);

        removing.Should().Throw<DomainException>();
        audioGuide.Recordings.Should().ContainSingle();
    }

    [Fact]
    public void Audio_guide_is_not_published_while_a_key_point_has_no_recording()
    {
        var tour = CreatePublishedTour();
        var audioGuide = new AudioGuide(tour.Id);
        Record(tour, audioGuide, tour.KeyPoints[0].Id);

        var publishing = () => new AudioGuidePolicy().Publish(tour, audioGuide);

        publishing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Audio_guide_is_published_when_every_key_point_has_a_recording()
    {
        var tour = CreatePublishedTour();
        var audioGuide = new AudioGuide(tour.Id);
        Record(tour, audioGuide, tour.KeyPoints[0].Id);
        Record(tour, audioGuide, tour.KeyPoints[1].Id);

        new AudioGuidePolicy().Publish(tour, audioGuide);

        audioGuide.IsPublished.Should().BeTrue();
        audioGuide.PublishedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }
}
