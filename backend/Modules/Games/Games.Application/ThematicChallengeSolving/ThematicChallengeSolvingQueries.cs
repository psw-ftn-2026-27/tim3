using Games.Application.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;

namespace Games.Application.ThematicChallengeSolving;

public sealed class ThematicChallengeSolvingQueries
{
    private readonly IThematicChallengeParticipationReadRepository _participationReadRepository;
    private readonly IThematicChallengePlayReadRepository _playReadRepository;

    public ThematicChallengeSolvingQueries(IThematicChallengeParticipationReadRepository participationReadRepository,
        IThematicChallengePlayReadRepository playReadRepository)
    {
        _participationReadRepository = participationReadRepository;
        _playReadRepository = playReadRepository;
    }

    public async Task<CurrentThematicChallengesToSolveDto> GetCurrentAsync(Guid explorerId)
    {
        var now = DateTime.UtcNow;

        var weekly = await _participationReadRepository.GetCurrentAsync(explorerId, ThematicChallengeKind.Weekly, now);
        var monthly = await _participationReadRepository.GetCurrentAsync(explorerId, ThematicChallengeKind.Monthly, now);

        return new CurrentThematicChallengesToSolveDto(weekly, monthly);
    }

    // P6: a thematic challenge that is not published or has expired is not found; a solved one is shown until it expires.
    public async Task<ThematicChallengePlayDto> GetByIdAsync(Guid explorerId, Guid thematicChallengeId)
    {
        var thematicChallenge = await _playReadRepository.GetByIdAsync(explorerId, thematicChallengeId, DateTime.UtcNow);
        if (thematicChallenge is null)
        {
            throw new NotFoundException($"Thematic challenge {thematicChallengeId} is not available.");
        }

        return thematicChallenge;
    }
}
