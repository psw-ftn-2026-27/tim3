using Exploration.Application.AudioGuideAuthoring;
using Exploration.Application.AudioGuides;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.AudioGuides;

internal sealed class AudioGuideReadRepository : IAudioGuideReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public AudioGuideReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The key points belong to the tour and the recordings to the audio guide, so the two are read
    // separately and joined here. A tour without an audio guide has no recording and is not published.
    public async Task<AudioGuideDto?> GetByTourAsync(Guid tourId, Guid authorId)
    {
        var keyPoints = await _dbContext.Tours
            .Where(tour => tour.Id == tourId && tour.AuthorId == authorId)
            .Select(tour => tour.KeyPoints
                .OrderBy(keyPoint => keyPoint.Order)
                .Select(keyPoint => new { keyPoint.Id, keyPoint.Order, keyPoint.Name })
                .ToList())
            .SingleOrDefaultAsync();
        if (keyPoints is null)
        {
            return null;
        }

        var audioGuide = await _dbContext.AudioGuides
            .Where(audioGuide => audioGuide.TourId == tourId)
            .Select(audioGuide => new
            {
                audioGuide.IsPublished,
                Recordings = audioGuide.Recordings
                    .Select(recording => new { recording.KeyPointId, recording.AudioAddress, recording.Transcript })
                    .ToList()
            })
            .SingleOrDefaultAsync();
        var recordings = audioGuide?.Recordings.ToDictionary(
            recording => recording.KeyPointId,
            recording => new AudioRecordingDto(recording.AudioAddress, recording.Transcript)) ?? [];

        return new AudioGuideDto(
            audioGuide?.IsPublished ?? false,
            keyPoints
                .Select(keyPoint => new AudioGuideKeyPointDto(
                    keyPoint.Id, keyPoint.Order, keyPoint.Name, recordings.GetValueOrDefault(keyPoint.Id)))
                .ToList());
    }
}
