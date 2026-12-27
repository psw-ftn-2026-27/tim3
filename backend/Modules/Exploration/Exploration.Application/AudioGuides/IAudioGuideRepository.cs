using Exploration.Domain.AudioGuides;

namespace Exploration.Application.AudioGuides;

public interface IAudioGuideRepository
{
    Task<AudioGuide?> GetByTourAsync(Guid tourId);
    void Add(AudioGuide audioGuide);
}
