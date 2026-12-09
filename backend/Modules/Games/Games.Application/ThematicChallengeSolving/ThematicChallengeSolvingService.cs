using Games.Application.SocialChallengeExecutions;
using Games.Application.SocialChallenges;
using Games.Application.ThematicChallengeParticipations;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.SocialChallenges;
using Games.Domain.ThematicChallengeParticipations;
using Shared.Domain.Exceptions;

namespace Games.Application.ThematicChallengeSolving;

// Activating a challenge from a chain happens through the activation of its type (quiz, location challenge,
// social challenge), so this group holds only the deactivation.
public sealed class ThematicChallengeSolvingService
{
    private readonly IThematicChallengeParticipationRepository _participationRepository;
    private readonly ISocialChallengeRepository _socialChallengeRepository;
    private readonly ISocialChallengeExecutionRepository _executionRepository;
    private readonly SocialChallengePlay _socialChallengePlay;
    private readonly IUnitOfWork _unitOfWork;

    public ThematicChallengeSolvingService(
        IThematicChallengeParticipationRepository participationRepository,
        ISocialChallengeRepository socialChallengeRepository,
        ISocialChallengeExecutionRepository executionRepository,
        SocialChallengePlay socialChallengePlay,
        IUnitOfWork unitOfWork)
    {
        _participationRepository = participationRepository;
        _socialChallengeRepository = socialChallengeRepository;
        _executionRepository = executionRepository;
        _socialChallengePlay = socialChallengePlay;
        _unitOfWork = unitOfWork;
    }

    public async Task DeactivateAsync(Guid explorerId, Guid thematicChallengeId)
    {
        var participation = await _participationRepository.GetAsync(explorerId, thematicChallengeId)
            ?? throw new NotFoundException($"You have not started thematic challenge {thematicChallengeId}.");
        var socialChallenge = await GetActiveSocialChallengeAsync(participation);
        var execution = await _executionRepository.GetActiveAsync(socialChallenge.Id);

        _socialChallengePlay.Deactivate(socialChallenge, execution, participation, explorerId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    // Only a social challenge can be deactivated, so an active quiz or location challenge is not found here.
    private async Task<SocialChallenge> GetActiveSocialChallengeAsync(ThematicChallengeParticipation participation)
    {
        var socialChallenge = participation.ActiveChallengeId is null
            ? null
            : await _socialChallengeRepository.GetByIdAsync(participation.ActiveChallengeId.Value);
        if (socialChallenge is null)
        {
            throw new DomainException("Only an active social challenge can be deactivated.");
        }
        return socialChallenge;
    }
}
