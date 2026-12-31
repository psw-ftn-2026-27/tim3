using FluentAssertions;
using Games.Domain.Chains;
using Games.Domain.Competitions;
using Games.Domain.Lobbies;
using Games.Domain.Locations;
using Games.Domain.SocialChallenges;
using Games.Domain.Races;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.Lobbies;

public class CompetitionGatheringTests
{
    private const double MetresPerDegreeOfLatitude = 6_371_000 * Math.PI / 180;
    private static readonly Location Square = new(45.2551, 19.8451);
    private static readonly DateTime Now = new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);

    private readonly CompetitionGathering _gathering = new();

    private static Competition CreateDraftCompetition() =>
        new(new CompetitionDetails("Trka kroz grad", "Ko će pre do cilja?", 500), CompetitionType.Individual, Square,
            new ParticipantLimits(10, null), TimeSpan.FromHours(1));

    private static Competition CreateActiveCompetition()
    {
        var competition = CreateDraftCompetition();
        competition.Publish();
        return competition;
    }

    private static SocialChallenge CreateGatheringOf(int peopleRequired, Competition competition) =>
        new("Podne na trgu", new ActivePeriod(new TimeOnly(12, 0), new TimeOnly(13, 0)), new Gathering(peopleRequired, 10),
            new Completion(0, "Podne je vaše!"), Square, new ChainMembership(ChainKind.Competition, competition.Id));

    // A position due north of the gathering location, the given number of metres away.
    private static Position PositionNorthOfSquare(double metres, DateTime setAt) =>
        new(new Location(Square.Latitude + metres / MetresPerDegreeOfLatitude, Square.Longitude), setAt);

    private Lobby OpenLobby(Competition competition, Guid explorerId) =>
        _gathering.Open(competition, [], null, null, explorerId, Now);

    private static void StartGame(Lobby lobby, DateTime gameStartsAt)
    {
        lobby.Join(WellKnownUsers.Explorer, 1, gameStartsAt.AddMinutes(-2));
        lobby.Join(WellKnownUsers.SecondExplorer, 1, gameStartsAt.AddMinutes(-1));
        lobby.Start(lobby.HostId, gameStartsAt - Lobby.CountdownDuration);
    }

    [Fact]
    public void Lobby_of_an_active_competition_is_opened_empty_and_hosted_by_its_opener()
    {
        var competition = CreateActiveCompetition();

        var lobby = _gathering.Open(competition, [], null, null, WellKnownUsers.Explorer, Now);

        lobby.CompetitionId.Should().Be(competition.Id);
        lobby.HostId.Should().Be(WellKnownUsers.Explorer);
        lobby.Members.Should().BeEmpty();
        lobby.StateAt(Now).Should().Be(LobbyState.Waiting);
    }

    [Fact]
    public void Smallest_team_is_as_large_as_the_most_demanding_social_challenge_in_the_chain()
    {
        var competition = new Competition(new CompetitionDetails("Trka kroz grad", "Ko će pre do cilja?", 500), CompetitionType.Team, Square,
            new ParticipantLimits(10, 5), TimeSpan.FromHours(1));
        competition.Publish();

        var lobby = _gathering.Open(competition, [CreateGatheringOf(2, competition), CreateGatheringOf(4, competition)],
            null, null, WellKnownUsers.Explorer, Now);

        lobby.MinTeamSize.Should().Be(4);
    }

    [Fact]
    public void Lobby_of_a_competition_that_is_not_active_cannot_be_opened()
    {
        var competition = CreateDraftCompetition();

        var opening = () => _gathering.Open(competition, [], null, null, WellKnownUsers.Explorer, Now);

        opening.Should().Throw<DomainException>();
    }

    [Fact]
    public void Second_lobby_of_a_competition_cannot_be_opened_while_the_first_waits()
    {
        var competition = CreateActiveCompetition();
        var first = OpenLobby(competition, WellKnownUsers.Explorer);

        var opening = () => _gathering.Open(competition, [], first, null, WellKnownUsers.SecondExplorer, Now);

        opening.Should().Throw<DomainException>();
    }

    [Fact]
    public void Second_lobby_of_a_competition_cannot_be_opened_while_a_game_is_played()
    {
        var competition = CreateActiveCompetition();
        var first = OpenLobby(competition, WellKnownUsers.Explorer);
        StartGame(first, Now.AddMinutes(5));

        var opening = () => _gathering.Open(competition, [], first, null, WellKnownUsers.ThirdExplorer, Now.AddMinutes(6));

        opening.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_lobby_of_a_competition_is_opened_after_the_previous_one_missed_its_deadline()
    {
        var competition = CreateActiveCompetition();
        var expired = OpenLobby(competition, WellKnownUsers.Explorer);

        var lobby = _gathering.Open(competition, [], expired, expired, WellKnownUsers.Explorer, Now + Lobby.StartDeadline);

        lobby.Should().NotBe(expired);
        lobby.Number.Should().Be(expired.Number + 1);
    }

    [Fact]
    public void Explorer_with_an_open_lobby_cannot_open_another()
    {
        var own = OpenLobby(CreateActiveCompetition(), WellKnownUsers.Explorer);

        var opening = () => _gathering.Open(CreateActiveCompetition(), [], null, own, WellKnownUsers.Explorer, Now);

        opening.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_at_the_edge_of_the_gathering_location_joins_the_lobby()
    {
        var competition = CreateActiveCompetition();
        var lobby = OpenLobby(competition, WellKnownUsers.Explorer);

        _gathering.Join(competition, lobby, null, null, WellKnownUsers.SecondExplorer, PositionNorthOfSquare(49.9, Now), Now);

        lobby.Members.Should().ContainSingle(member => member.ExplorerId == WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public void Explorer_away_from_the_gathering_location_cannot_join_even_the_lobby_they_opened()
    {
        var competition = CreateActiveCompetition();
        var lobby = OpenLobby(competition, WellKnownUsers.Explorer);

        var joining = () => _gathering.Join(competition, lobby, null, null, WellKnownUsers.Explorer, PositionNorthOfSquare(50.1, Now), Now);

        joining.Should().Throw<DomainException>();
        lobby.Members.Should().BeEmpty();
    }

    [Fact]
    public void Explorer_with_a_stale_position_cannot_join_the_lobby()
    {
        var competition = CreateActiveCompetition();
        var lobby = OpenLobby(competition, WellKnownUsers.Explorer);
        var stalePosition = PositionNorthOfSquare(0, Now - Position.MaxAge - TimeSpan.FromSeconds(1));

        var joining = () => _gathering.Join(competition, lobby, null, null, WellKnownUsers.Explorer, stalePosition, Now);

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_in_one_lobby_cannot_join_another()
    {
        var current = OpenLobby(CreateActiveCompetition(), WellKnownUsers.Explorer);
        current.Join(WellKnownUsers.SecondExplorer, 1, Now);
        var competition = CreateActiveCompetition();
        var lobby = OpenLobby(competition, WellKnownUsers.ThirdExplorer);

        var joining = () => _gathering.Join(competition, lobby, current, null, WellKnownUsers.SecondExplorer, PositionNorthOfSquare(0, Now), Now);

        joining.Should().Throw<DomainException>();
        lobby.Members.Should().BeEmpty();
    }

    [Fact]
    public void Explorer_joins_a_new_lobby_after_the_previous_one_missed_its_deadline()
    {
        var expired = OpenLobby(CreateActiveCompetition(), WellKnownUsers.Explorer);
        expired.Join(WellKnownUsers.SecondExplorer, 1, Now);
        var later = Now + Lobby.StartDeadline;
        var competition = CreateActiveCompetition();
        var lobby = _gathering.Open(competition, [], null, null, WellKnownUsers.ThirdExplorer, later);

        _gathering.Join(competition, lobby, expired, null, WellKnownUsers.SecondExplorer, PositionNorthOfSquare(0, later), later);

        lobby.JoinNumberOf(WellKnownUsers.SecondExplorer).Should().Be(2);
    }

    [Fact]
    public void Retiring_a_competition_closes_its_lobby_that_was_not_started()
    {
        var competition = CreateActiveCompetition();
        var lobby = OpenLobby(competition, WellKnownUsers.Explorer);

        _gathering.Retire(competition, lobby, Now);

        competition.Status.Should().Be(CompetitionStatus.Retired);
        lobby.StateAt(Now).Should().Be(LobbyState.Closed);
    }

    [Fact]
    public void Retiring_a_competition_leaves_its_game_in_progress()
    {
        var competition = CreateActiveCompetition();
        var lobby = OpenLobby(competition, WellKnownUsers.Explorer);
        StartGame(lobby, Now.AddMinutes(5));

        _gathering.Retire(competition, lobby, Now.AddMinutes(6));

        competition.Status.Should().Be(CompetitionStatus.Retired);
        lobby.StateAt(Now.AddMinutes(6)).Should().Be(LobbyState.Playing);
    }

    [Fact]
    public void Explorer_who_abandoned_their_race_joins_another_lobby_while_it_is_still_played()
    {
        var current = OpenLobby(CreateActiveCompetition(), WellKnownUsers.Explorer);
        StartGame(current, Now.AddMinutes(5));
        var later = Now.AddMinutes(10);
        var race = new Race(current, [Guid.NewGuid()], later);
        race.Abandon(WellKnownUsers.SecondExplorer, later);
        var competition = CreateActiveCompetition();
        var lobby = _gathering.Open(competition, [], null, null, WellKnownUsers.ThirdExplorer, later);

        _gathering.Join(competition, lobby, current, race, WellKnownUsers.SecondExplorer, PositionNorthOfSquare(0, later), later);

        lobby.Members.Should().ContainSingle(member => member.ExplorerId == WellKnownUsers.SecondExplorer);
    }
}
