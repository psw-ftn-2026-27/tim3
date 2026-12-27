using Exploration.Application.AudioGuides;
using Exploration.Application.Tours;
using Exploration.Domain.AudioGuides;
using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Application.AudioGuideAuthoring;

public sealed class AudioGuideAuthoringService
{
    private readonly ITourRepository _tourRepository;
    private readonly IAudioGuideRepository _audioGuideRepository;
    private readonly AudioGuidePolicy _audioGuidePolicy;
    private readonly IUnitOfWork _unitOfWork;

    public AudioGuideAuthoringService(
        ITourRepository tourRepository,
        IAudioGuideRepository audioGuideRepository,
        AudioGuidePolicy audioGuidePolicy,
        IUnitOfWork unitOfWork)
    {
        _tourRepository = tourRepository;
        _audioGuideRepository = audioGuideRepository;
        _audioGuidePolicy = audioGuidePolicy;
        _unitOfWork = unitOfWork;
    }

    // The audio guide comes into being with the first recording of the tour.
    public async Task RecordKeyPointAsync(Guid tourId, Guid keyPointId, Guid authorId, RecordKeyPointDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var audioGuide = await _audioGuideRepository.GetByTourAsync(tourId);
        if (audioGuide is null)
        {
            audioGuide = new AudioGuide(tourId);
            _audioGuideRepository.Add(audioGuide);
        }

        _audioGuidePolicy.Record(tour, audioGuide, keyPointId, dto.AudioAddress, dto.Transcript);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveRecordingAsync(Guid tourId, Guid keyPointId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var audioGuide = await GetAudioGuideAsync(tourId);

        _audioGuidePolicy.RemoveRecording(tour, audioGuide, keyPointId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task PublishAsync(Guid tourId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var audioGuide = await GetAudioGuideAsync(tourId);

        _audioGuidePolicy.Publish(tour, audioGuide);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }

    private async Task<AudioGuide> GetAudioGuideAsync(Guid tourId)
    {
        return await _audioGuideRepository.GetByTourAsync(tourId)
            ?? throw new NotFoundException($"Tour {tourId} has no audio guide.");
    }
}
