using Exploration.Application.AudioGuides;
using Shared.Domain.Exceptions;

namespace Exploration.Application.AudioGuideAuthoring;

public sealed class AudioGuideAuthoringQueries
{
    private readonly IAudioGuideReadRepository _audioGuideReadRepository;

    public AudioGuideAuthoringQueries(IAudioGuideReadRepository audioGuideReadRepository)
    {
        _audioGuideReadRepository = audioGuideReadRepository;
    }

    // Another author's tour is reported as missing, as for the other authoring use cases.
    public async Task<AudioGuideDto> GetAudioGuideAsync(Guid tourId, Guid authorId)
    {
        return await _audioGuideReadRepository.GetByTourAsync(tourId, authorId)
            ?? throw new NotFoundException($"Tour {tourId} does not exist.");
    }
}
