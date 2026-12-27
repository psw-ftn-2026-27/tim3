using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.AudioGuides;

// The audio guide of one tour, with at most one recording per key point. The tour is referred to
// by ID only; the rules that also need the tour live in AudioGuidePolicy.
public sealed class AudioGuide : AggregateRoot
{
    private readonly List<AudioRecording> _recordings = [];

    public Guid TourId { get; private set; }
    public bool IsPublished { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public IReadOnlyList<AudioRecording> Recordings => _recordings;

    private AudioGuide() { }

    public AudioGuide(Guid tourId) : base(Guid.NewGuid())
    {
        TourId = tourId;
    }

    // A key point that already has a recording gets the new one in its place.
    public void Record(Guid keyPointId, string audioAddress, string transcript)
    {
        var recording = new AudioRecording(keyPointId, audioAddress, transcript);

        _recordings.RemoveAll(existing => existing.KeyPointId == keyPointId);
        _recordings.Add(recording);
    }

    public void RemoveRecording(Guid keyPointId)
    {
        if (IsPublished)
        {
            throw new DomainException("A recording of a published audio guide can be replaced, but not removed.");
        }

        var removed = _recordings.RemoveAll(recording => recording.KeyPointId == keyPointId);
        if (removed == 0)
        {
            throw new NotFoundException($"Key point {keyPointId} has no recording.");
        }
    }

    // Only AudioGuidePolicy publishes the guide, because publishing also needs the tour.
    internal void Publish()
    {
        if (IsPublished)
        {
            throw new DomainException("The audio guide is already published.");
        }

        IsPublished = true;
        PublishedAt = DateTime.UtcNow;
    }
}
