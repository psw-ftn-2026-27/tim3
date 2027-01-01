using Games.Application.Competitions;
using Games.Application.Lobbies;
using Games.Application.Races;
using Games.Domain.Lobbies;
using Games.Domain.Races;
using Identity.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.CompetitionRacing;

public sealed class CompetitionRacingQueries
{
    private readonly ILobbyRepository _lobbyRepository;
    private readonly RaceLoader _raceLoader;
    private readonly ICompetitionReadRepository _competitionReadRepository;
    private readonly IIdentityApi _identityApi;

    public CompetitionRacingQueries(
        ILobbyRepository lobbyRepository,
        RaceLoader raceLoader,
        ICompetitionReadRepository competitionReadRepository,
        IIdentityApi identityApi)
    {
        _lobbyRepository = lobbyRepository;
        _raceLoader = raceLoader;
        _competitionReadRepository = competitionReadRepository;
        _identityApi = identityApi;
    }

    // The state and the end of a race are derived by the race from the current time, so it is loaded as an aggregate
    // instead of repeating that derivation in SQL.
    public async Task<RaceDto> GetRaceAsync(Guid lobbyId, Guid explorerId)
    {
        var now = DateTime.UtcNow;
        var lobby = await _lobbyRepository.GetByIdAsync(lobbyId);
        if (lobby is null)
        {
            throw new NotFoundException($"Lobby {lobbyId} does not exist.");
        }
        var competition = await _competitionReadRepository.GetByIdAsync(lobby.CompetitionId);
        if (competition is null)
        {
            throw new NotFoundException($"Competition {lobby.CompetitionId} does not exist.");
        }
        var race = await _raceLoader.ReadAsync(lobby, now);
        var chain = await _raceLoader.GetChainAsync(lobby.CompetitionId);
        var mine = race.ParticipantOf(explorerId);
        var state = race.StateAt(now);

        return new RaceDto(
            lobby.Id,
            competition.Name,
            competition.Type,
            state,
            state == RaceState.Closed ? null : (int)Math.Ceiling((race.EndsAt - now).TotalSeconds),
            race.IsCompeting(explorerId, now),
            mine?.Members.Single(member => member.ExplorerId == explorerId).ExperienceGained,
            chain
                .Select(challenge => new RaceChallengeDto(challenge.Id, challenge.Type, challenge.Name,
                    challenge.Latitude, challenge.Longitude, mine?.SolvedChallengeIds.Contains(challenge.Id) == true))
                .ToList(),
            await GetStandingsAsync(race, lobby, mine));
    }

    private async Task<List<RaceParticipantDto>> GetStandingsAsync(Race race, Lobby lobby, RaceParticipant? mine)
    {
        var names = await GetNamesAsync(race, lobby);

        return race.Participants
            .Select(participant => new RaceParticipantDto(IdOf(participant), names.GetValueOrDefault(IdOf(participant), ""),
                participant == mine, participant.Place, participant.SolvedChallengeIds.Count, participant.FinishedAt))
            .OrderBy(participant => participant.Place ?? int.MaxValue)
            .ThenByDescending(participant => participant.SolvedCount)
            .ThenBy(participant => participant.Name)
            .ToList();
    }

    // Teams keep their names in the lobby, and players in Identity.
    private async Task<Dictionary<Guid, string>> GetNamesAsync(Race race, Lobby lobby)
    {
        if (lobby.Teams.Count > 0)
        {
            return lobby.Teams.ToDictionary(team => team.Id, team => team.Name);
        }

        var names = await _identityApi.GetDisplayNamesAsync(race.Participants.Select(IdOf).ToList());
        return names.ToDictionary(name => name.UserId, name => name.DisplayName);
    }

    private static Guid IdOf(RaceParticipant participant) => participant.TeamId ?? participant.Members[0].ExplorerId;
}
