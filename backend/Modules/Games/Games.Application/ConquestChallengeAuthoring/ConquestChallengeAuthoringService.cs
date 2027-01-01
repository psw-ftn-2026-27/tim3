using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Application.ConquestChallengeAuthoring;

public sealed class ConquestChallengeAuthoringService
{
    private readonly IQuizRepository _quizRepository;
    private readonly ILocationChallengeRepository _locationChallengeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ConquestChallengeAuthoringService(
        IQuizRepository quizRepository,
        ILocationChallengeRepository locationChallengeRepository,
        IUnitOfWork unitOfWork)
    {
        _quizRepository = quizRepository;
        _locationChallengeRepository = locationChallengeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task UseQuizForConquestAsync(Guid quizId)
    {
        var quiz = await GetQuizAsync(quizId);

        quiz.UseForConquest();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveQuizFromConquestAsync(Guid quizId)
    {
        var quiz = await GetQuizAsync(quizId);

        quiz.RemoveFromConquest();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task UseLocationChallengeForConquestAsync(Guid locationChallengeId)
    {
        var locationChallenge = await GetLocationChallengeAsync(locationChallengeId);

        locationChallenge.UseForConquest();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveLocationChallengeFromConquestAsync(Guid locationChallengeId)
    {
        var locationChallenge = await GetLocationChallengeAsync(locationChallengeId);

        locationChallenge.RemoveFromConquest();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Quiz> GetQuizAsync(Guid quizId)
    {
        var quiz = await _quizRepository.GetByIdAsync(quizId);
        if (quiz is null)
        {
            throw new NotFoundException($"Quiz {quizId} does not exist.");
        }
        return quiz;
    }

    private async Task<LocationChallenge> GetLocationChallengeAsync(Guid locationChallengeId)
    {
        var locationChallenge = await _locationChallengeRepository.GetByIdAsync(locationChallengeId);
        if (locationChallenge is null)
        {
            throw new NotFoundException($"Location challenge {locationChallengeId} does not exist.");
        }
        return locationChallenge;
    }
}
