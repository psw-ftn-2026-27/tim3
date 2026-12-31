using Games.Application.LocationChallengeParticipations;
using Games.Application.Races;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.LocationChallengeSolving;

public sealed class LocationChallengeSolvingQueries
{
    private readonly ILocationChallengeParticipationReadRepository _participationReadRepository;
    private readonly RaceLoader _raceLoader;

    public LocationChallengeSolvingQueries(
        ILocationChallengeParticipationReadRepository participationReadRepository,
        RaceLoader raceLoader)
    {
        _participationReadRepository = participationReadRepository;
        _raceLoader = raceLoader;
    }

    public Task<PageResult<LocationChallengeToSolveDto>> GetAllAsync(Guid explorerId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _participationReadRepository.GetPageAsync(explorerId, page, pageSize);
    }

    // The photos of a challenge from a competition are revealed only to those who take part in the game, once it has begun.
    public async Task<LocationChallengeHuntDto> GetByIdAsync(Guid explorerId, Guid locationChallengeId, Guid? lobbyId)
    {
        if (lobbyId is not null)
        {
            await _raceLoader.ReadParticipantAsync(explorerId, lobbyId.Value, DateTime.UtcNow);
        }
        var locationChallenge = await _participationReadRepository.GetByIdAsync(explorerId, locationChallengeId, lobbyId);
        if (locationChallenge is null)
        {
            throw new NotFoundException($"Location challenge {locationChallengeId} does not exist.");
        }

        return locationChallenge;
    }
}
