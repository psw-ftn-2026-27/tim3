using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Games.Application.ThematicChallenges;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;

namespace Games.Application.ThematicChallengeLifecycle;

public sealed class ThematicChallengeLifecycleService
{
    private readonly IThematicChallengeRepository _thematicChallengeRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly ISocialChallengeRepository _socialChallengeRepository;
    private readonly ILocationChallengeRepository _locationChallengeRepository;
    private readonly ThematicChallengePublishing _thematicChallengePublishing;
    private readonly IUnitOfWork _unitOfWork;

    public ThematicChallengeLifecycleService(
        IThematicChallengeRepository thematicChallengeRepository,
        IQuizRepository quizRepository,
        ISocialChallengeRepository socialChallengeRepository,
        ILocationChallengeRepository locationChallengeRepository,
        ThematicChallengePublishing thematicChallengePublishing,
        IUnitOfWork unitOfWork)
    {
        _thematicChallengeRepository = thematicChallengeRepository;
        _quizRepository = quizRepository;
        _socialChallengeRepository = socialChallengeRepository;
        _locationChallengeRepository = locationChallengeRepository;
        _thematicChallengePublishing = thematicChallengePublishing;
        _unitOfWork = unitOfWork;
    }

    // The thematic challenge and every challenge in its chain are published in one save, or none of them is.
    public async Task PublishAsync(Guid thematicChallengeId)
    {
        var thematicChallenge = await _thematicChallengeRepository.GetByIdAsync(thematicChallengeId);
        if (thematicChallenge is null)
        {
            throw new NotFoundException($"Thematic challenge {thematicChallengeId} does not exist.");
        }
        var quizzes = await _quizRepository.GetByThematicChallengeAsync(thematicChallengeId);
        var socialChallenges = await _socialChallengeRepository.GetByThematicChallengeAsync(thematicChallengeId);
        var locationChallenges = await _locationChallengeRepository.GetByThematicChallengeAsync(thematicChallengeId);
        var previous = await _thematicChallengeRepository.GetLastPublishedAsync(thematicChallenge.Kind);

        _thematicChallengePublishing.Publish(thematicChallenge, quizzes, socialChallenges, locationChallenges,
            previous, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }
}
