using Games.Application.Competitions;
using Games.Application.Lobbies;
using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Games.Domain.Lobbies;
using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.CompetitionLobbyGathering;

public sealed class CompetitionLobbyGatheringQueries
{
    private readonly ILobbyRepository _lobbyRepository;
    private readonly ICompetitionReadRepository _competitionReadRepository;
    private readonly IQuizReadRepository _quizReadRepository;
    private readonly ISocialChallengeReadRepository _socialChallengeReadRepository;
    private readonly ILocationChallengeReadRepository _locationChallengeReadRepository;
    private readonly IIdentityApi _identityApi;

    public CompetitionLobbyGatheringQueries(
        ILobbyRepository lobbyRepository,
        ICompetitionReadRepository competitionReadRepository,
        IQuizReadRepository quizReadRepository,
        ISocialChallengeReadRepository socialChallengeReadRepository,
        ILocationChallengeReadRepository locationChallengeReadRepository,
        IIdentityApi identityApi)
    {
        _lobbyRepository = lobbyRepository;
        _competitionReadRepository = competitionReadRepository;
        _quizReadRepository = quizReadRepository;
        _socialChallengeReadRepository = socialChallengeReadRepository;
        _locationChallengeReadRepository = locationChallengeReadRepository;
        _identityApi = identityApi;
    }

    // The state of a lobby is derived by the lobby from the current time, so lobbies are loaded as aggregates
    // instead of repeating that derivation in SQL.
    public async Task<PageResult<ActiveCompetitionDto>> GetActiveCompetitionsAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var now = DateTime.UtcNow;
        var lobbies = await _lobbyRepository.GetLatestOfActiveCompetitionsAsync();
        var idsWithOpenLobby = lobbies
            .Where(lobby => lobby.StateAt(now) is LobbyState.Waiting or LobbyState.Countdown)
            .Select(lobby => lobby.CompetitionId)
            .ToList();

        var competitions = await _competitionReadRepository.GetActivePageAsync(idsWithOpenLobby, page, pageSize);

        var currentLobbies = lobbies
            .Where(lobby => lobby.StateAt(now) != LobbyState.Closed)
            .ToDictionary(lobby => lobby.CompetitionId);
        // Of the latest two games that began, only the later one can still be played.
        var lastFinishedLobbyIds = (await _lobbyRepository.GetLatestTwoStartedOfActiveCompetitionsAsync())
            .Where(lobby => lobby.HasGameBegunAt(now) && lobby.StateAt(now) == LobbyState.Closed)
            .GroupBy(lobby => lobby.CompetitionId)
            .ToDictionary(finished => finished.Key, finished => finished.MaxBy(lobby => lobby.Number)!.Id);
        var items = competitions.Items
            .Select(competition => currentLobbies.TryGetValue(competition.Id, out var lobby)
                ? competition with { LobbyId = lobby.Id, LobbyState = lobby.StateAt(now) }
                : competition)
            .Select(competition => lastFinishedLobbyIds.TryGetValue(competition.Id, out var lobbyId)
                ? competition with { LastFinishedLobbyId = lobbyId }
                : competition)
            .ToList();
        return new PageResult<ActiveCompetitionDto>(items, competitions.TotalCount);
    }

    public async Task<LobbyDto> GetLobbyAsync(Guid lobbyId)
    {
        var now = DateTime.UtcNow;
        var lobby = await _lobbyRepository.GetByIdAsync(lobbyId);
        if (lobby is null)
        {
            throw new NotFoundException($"Lobby {lobbyId} does not exist.");
        }
        var competition = await GetCompetitionWithChainAsync(lobby.CompetitionId);
        var names = await GetDisplayNamesAsync(lobby);
        var timeLeft = lobby.TimeLeftAt(now);

        return new LobbyDto(
            lobby.Id,
            lobby.StateAt(now),
            timeLeft is null ? null : (int)Math.Ceiling(timeLeft.Value.TotalSeconds),
            lobby.OpenedBy,
            lobby.HostId,
            names.GetValueOrDefault(lobby.HostId, ""),
            lobby.Members
                .OrderBy(member => member.JoinedAt)
                .Select(member => new LobbyPlayerDto(member.ExplorerId, names.GetValueOrDefault(member.ExplorerId, ""), member.TeamId))
                .ToList(),
            lobby.Teams
                .OrderBy(team => team.Name)
                .ThenBy(team => team.Id)
                .Select(team => new LobbyTeamDto(team.Id, team.Name, team.CreatedBy))
                .ToList(),
            competition);
    }

    // The chain is made of three aggregates, so each one's read repository projects its own part.
    private async Task<CompetitionDto> GetCompetitionWithChainAsync(Guid competitionId)
    {
        var competition = await _competitionReadRepository.GetByIdAsync(competitionId);
        if (competition is null)
        {
            throw new NotFoundException($"Competition {competitionId} does not exist.");
        }

        var quizzes = await _quizReadRepository.GetByCompetitionAsync(competitionId);
        var socialChallenges = await _socialChallengeReadRepository.GetByCompetitionAsync(competitionId);
        var locationChallenges = await _locationChallengeReadRepository.GetByCompetitionAsync(competitionId);

        return competition with { Chain = [.. quizzes, .. socialChallenges, .. locationChallenges] };
    }

    // The host may be the explorer who opened the lobby without joining it, so the host is asked for as well.
    private async Task<Dictionary<Guid, string>> GetDisplayNamesAsync(Lobby lobby)
    {
        var explorerIds = lobby.Members
            .Select(member => member.ExplorerId)
            .Append(lobby.HostId)
            .Distinct()
            .ToList();

        var names = await _identityApi.GetDisplayNamesAsync(explorerIds);
        return names.ToDictionary(name => name.UserId, name => name.DisplayName);
    }
}
