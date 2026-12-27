using Exploration.Application.AudioGuideAuthoring;

namespace Exploration.Application.AudioGuides;

public interface IAudioGuideReadRepository
{
    Task<AudioGuideDto?> GetByTourAsync(Guid tourId, Guid authorId);
}
