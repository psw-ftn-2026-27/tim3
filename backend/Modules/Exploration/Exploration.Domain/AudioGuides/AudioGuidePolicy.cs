using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.AudioGuides;

// Recording, removing and publishing depend on the tour as well as on the audio guide, so these
// rules live here rather than in a single aggregate.
public sealed class AudioGuidePolicy
{
    public void Record(Tour tour, AudioGuide audioGuide, Guid keyPointId, string audioAddress, string transcript)
    {
        EnsurePublished(tour);
        if (tour.KeyPoints.All(keyPoint => keyPoint.Id != keyPointId))
        {
            throw new DomainException("A recording can be made only for a key point of the tour.");
        }

        audioGuide.Record(keyPointId, audioAddress, transcript);
    }

    public void RemoveRecording(Tour tour, AudioGuide audioGuide, Guid keyPointId)
    {
        EnsurePublished(tour);

        audioGuide.RemoveRecording(keyPointId);
    }

    public void Publish(Tour tour, AudioGuide audioGuide)
    {
        EnsurePublished(tour);
        var recordedKeyPointIds = audioGuide.Recordings.Select(recording => recording.KeyPointId).ToList();
        if (tour.KeyPoints.Any(keyPoint => !recordedKeyPointIds.Contains(keyPoint.Id)))
        {
            throw new DomainException("An audio guide can be published only when every key point has a recording.");
        }

        audioGuide.Publish();
    }

    private static void EnsurePublished(Tour tour)
    {
        if (tour.Status != TourStatus.Published)
        {
            throw new DomainException("An audio guide can be changed only while the tour is published.");
        }
    }
}
