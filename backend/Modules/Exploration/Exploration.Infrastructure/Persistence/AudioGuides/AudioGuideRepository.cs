using Exploration.Application.AudioGuides;
using Exploration.Domain.AudioGuides;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.AudioGuides;

internal sealed class AudioGuideRepository : IAudioGuideRepository
{
    private readonly ExplorationDbContext _dbContext;

    public AudioGuideRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The recordings are stored with the audio guide, so they load with it.
    public Task<AudioGuide?> GetByTourAsync(Guid tourId)
    {
        return _dbContext.AudioGuides.FirstOrDefaultAsync(audioGuide => audioGuide.TourId == tourId);
    }

    public void Add(AudioGuide audioGuide)
    {
        _dbContext.AudioGuides.Add(audioGuide);
    }
}
