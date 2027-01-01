using Games.Application.Lobbies;
using Games.Application.Races;
using Games.Domain.Races;
using Shared.Domain.Exceptions;

namespace Games.Application.CompetitionRacing;

// The challenges in a race are activated and solved through the commands of their types (quiz, location challenge,
// social challenge), so this group holds only the abandonment.
public sealed class CompetitionRacingService
{
    private readonly ILobbyRepository _lobbyRepository;
    private readonly RaceLoader _raceLoader;
    private readonly CompetitionRace _competitionRace;
    private readonly RaceEndNotifier _raceEndNotifier;
    private readonly IUnitOfWork _unitOfWork;

    public CompetitionRacingService(
        ILobbyRepository lobbyRepository,
        RaceLoader raceLoader,
        CompetitionRace competitionRace,
        RaceEndNotifier raceEndNotifier,
        IUnitOfWork unitOfWork)
    {
        _lobbyRepository = lobbyRepository;
        _raceLoader = raceLoader;
        _competitionRace = competitionRace;
        _raceEndNotifier = raceEndNotifier;
        _unitOfWork = unitOfWork;
    }

    public async Task AbandonAsync(Guid lobbyId, Guid explorerId)
    {
        var now = DateTime.UtcNow;
        var lobby = await _lobbyRepository.GetByIdAsync(lobbyId);
        if (lobby is null)
        {
            throw new NotFoundException($"Lobby {lobbyId} does not exist.");
        }
        var race = await _raceLoader.LoadAsync(lobby, now);

        _competitionRace.Abandon(race, lobby, explorerId, now);
        await _unitOfWork.SaveChangesAsync();

        await _raceEndNotifier.NotifyOthersIfClosedAsync(race, explorerId);
    }
}
