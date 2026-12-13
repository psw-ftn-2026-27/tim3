using Shared.Domain.Exceptions;

namespace Games.Application.ThematicChallenges;

// A challenge in a thematic challenge's chain is added, changed and removed only while that chain may change.
// The quiz, social challenge and location challenge services all ask the same question, so they share this class.
public sealed class ThematicChallengeChainGuard
{
    private readonly IThematicChallengeRepository _thematicChallengeRepository;

    public ThematicChallengeChainGuard(IThematicChallengeRepository thematicChallengeRepository)
    {
        _thematicChallengeRepository = thematicChallengeRepository;
    }

    public async Task EnsureEditableAsync(Guid? thematicChallengeId)
    {
        if (thematicChallengeId is null)
        {
            return;
        }

        var thematicChallenge = await _thematicChallengeRepository.GetByIdAsync(thematicChallengeId.Value);
        if (thematicChallenge is null)
        {
            throw new NotFoundException($"Thematic challenge {thematicChallengeId} does not exist.");
        }
        thematicChallenge.EnsureChainEditable();
    }
}
