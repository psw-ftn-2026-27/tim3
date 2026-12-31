using Games.Application.Competitions;
using Games.Application.ExplorerExperiences;
using Games.Application.Lobbies;
using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Games.Domain.ExplorerExperiences;
using Games.Domain.Lobbies;
using Games.Domain.Races;
using Shared.Domain.Exceptions;

namespace Games.Application.Races;

// Nobody writes the end of a countdown to the database, so a race is stored only with the first action in the game.
// The racing group and the quiz, location challenge and social challenge groups all need the race of a lobby whether
// it is stored or not, so they share this class.
public sealed class RaceLoader
{
    private readonly IRaceRepository _raceRepository;
    private readonly ILobbyRepository _lobbyRepository;
    private readonly ICompetitionRepository _competitionRepository;
    private readonly IQuizReadRepository _quizReadRepository;
    private readonly ISocialChallengeReadRepository _socialChallengeReadRepository;
    private readonly ILocationChallengeReadRepository _locationChallengeReadRepository;
    private readonly ExplorerExperienceLoader _explorerExperienceLoader;

    public RaceLoader(
        IRaceRepository raceRepository,
        ILobbyRepository lobbyRepository,
        ICompetitionRepository competitionRepository,
        IQuizReadRepository quizReadRepository,
        ISocialChallengeReadRepository socialChallengeReadRepository,
        ILocationChallengeReadRepository locationChallengeReadRepository,
        ExplorerExperienceLoader explorerExperienceLoader)
    {
        _raceRepository = raceRepository;
        _lobbyRepository = lobbyRepository;
        _competitionRepository = competitionRepository;
        _quizReadRepository = quizReadRepository;
        _socialChallengeReadRepository = socialChallengeReadRepository;
        _locationChallengeReadRepository = locationChallengeReadRepository;
        _explorerExperienceLoader = explorerExperienceLoader;
    }

    // For queries: a race that is not stored yet is only read from the lobby.
    public async Task<Race> ReadAsync(Lobby lobby, DateTime now)
    {
        return await _raceRepository.GetByLobbyAsync(lobby.Id) ?? await CreateAsync(lobby, now);
    }

    // For commands: a race that is not stored yet is stored with the command's save.
    public async Task<Race> LoadAsync(Lobby lobby, DateTime now)
    {
        var race = await _raceRepository.GetByLobbyAsync(lobby.Id);
        if (race is null)
        {
            race = await CreateAsync(lobby, now);
            _raceRepository.Add(race);
        }
        return race;
    }

    // The race a challenge is activated in, or, outside a race, the one the explorer may still be competing in.
    // Only the latest joined lobby can hold the explorer, because they are in one at a time.
    public async Task<Race?> LoadForActivationAsync(Guid explorerId, Guid? lobbyId, DateTime now)
    {
        if (lobbyId is not null)
        {
            return await LoadAsync(await GetLobbyAsync(lobbyId.Value), now);
        }

        var latestJoined = await _lobbyRepository.GetLatestJoinedByAsync(explorerId);
        return latestJoined is not null && latestJoined.HasGameBegunAt(now)
            ? await ReadAsync(latestJoined, now)
            : null;
    }

    // What solving a challenge in the race of the lobby needs, or null for a challenge solved outside a race.
    public async Task<CompetitionRun?> LoadRunAsync(Guid explorerId, Guid? lobbyId, DateTime now)
    {
        if (lobbyId is null)
        {
            return null;
        }

        var lobby = await GetLobbyAsync(lobbyId.Value);
        var race = await LoadAsync(lobby, now);
        var competition = await _competitionRepository.GetByIdAsync(lobby.CompetitionId);
        if (competition is null)
        {
            throw new NotFoundException($"Competition {lobby.CompetitionId} does not exist.");
        }
        var memberExperiences = new List<ExplorerExperience>();
        foreach (var member in race.ParticipantOf(explorerId)?.Members ?? [])
        {
            memberExperiences.Add(await _explorerExperienceLoader.LoadAsync(member.ExplorerId));
        }
        var day = CompetitionRace.DayOf(now);
        var rewardedToday = await _raceRepository.GetRewardedExplorerIdsAsync(competition.Id, day.From, day.To);

        return new CompetitionRun(race, lobby, competition.Details.ExperienceGained, memberExperiences, rewardedToday);
    }

    // For queries about a challenge in a race: the player or team the explorer races as.
    public async Task<RaceParticipant> ReadParticipantAsync(Guid explorerId, Guid lobbyId, DateTime now)
    {
        var race = await ReadAsync(await GetLobbyAsync(lobbyId), now);
        return race.ParticipantOf(explorerId)
            ?? throw new NotFoundException($"You do not take part in the game of lobby {lobbyId}.");
    }

    // The chain is made of three aggregates, so each one's read repository projects its own part.
    public async Task<List<CompetitionChallengeDto>> GetChainAsync(Guid competitionId)
    {
        var quizzes = await _quizReadRepository.GetByCompetitionAsync(competitionId);
        var socialChallenges = await _socialChallengeReadRepository.GetByCompetitionAsync(competitionId);
        var locationChallenges = await _locationChallengeReadRepository.GetByCompetitionAsync(competitionId);

        return [.. quizzes, .. socialChallenges, .. locationChallenges];
    }

    private async Task<Race> CreateAsync(Lobby lobby, DateTime now)
    {
        var chain = await GetChainAsync(lobby.CompetitionId);
        return new Race(lobby, chain.Select(challenge => challenge.Id).ToList(), now);
    }

    private async Task<Lobby> GetLobbyAsync(Guid lobbyId)
    {
        var lobby = await _lobbyRepository.GetByIdAsync(lobbyId);
        if (lobby is null)
        {
            throw new NotFoundException($"Lobby {lobbyId} does not exist.");
        }
        return lobby;
    }
}
