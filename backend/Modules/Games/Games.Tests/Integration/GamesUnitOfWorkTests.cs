using FluentAssertions;
using Games.Application;
using Games.Domain.Lobbies;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration;

// An exception to two testing rules, for the same reason as MapsUnitOfWorkTests: these tests write
// through a context and test the unit of work on its own. Two requests get in each other's way only
// when they interleave, which no single HTTP request can make happen reliably.
public class GamesUnitOfWorkTests : BaseIntegrationTest
{
    public GamesUnitOfWorkTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Of_two_players_who_join_the_lobby_at_the_same_time_only_the_first_is_stored()
    {
        var lobbyId = LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id;
        using var firstContext = Factory.CreateContext<GamesDbContext>();
        using var secondContext = Factory.CreateContext<GamesDbContext>();
        var readByFirst = firstContext.Lobbies.Single(lobby => lobby.Id == lobbyId);
        var readBySecond = secondContext.Lobbies.Single(lobby => lobby.Id == lobbyId);
        readByFirst.Join(WellKnownUsers.NinthExplorer, 1, DateTime.UtcNow);
        readBySecond.Join(WellKnownUsers.FourthExplorer, 1, DateTime.UtcNow);
        await ((IUnitOfWork)firstContext).SaveChangesAsync();

        var secondSave = () => ((IUnitOfWork)secondContext).SaveChangesAsync();

        await secondSave.Should().ThrowAsync<DomainException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Lobbies.Single(lobby => lobby.Id == lobbyId)
            .Members.Should().ContainSingle().Which.ExplorerId.Should().Be(WellKnownUsers.NinthExplorer);
    }

    [Fact]
    public async Task Of_two_lobbies_an_explorer_joins_at_the_same_time_only_the_first_is_stored()
    {
        var firstLobbyId = LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id;
        var secondLobbyId = LobbySeed.StartableLobbyOpenedBySixthExplorer.Id;
        using var firstContext = Factory.CreateContext<GamesDbContext>();
        using var secondContext = Factory.CreateContext<GamesDbContext>();
        firstContext.Lobbies.Single(lobby => lobby.Id == firstLobbyId).Join(WellKnownUsers.NinthExplorer, 1, DateTime.UtcNow);
        secondContext.Lobbies.Single(lobby => lobby.Id == secondLobbyId).Join(WellKnownUsers.NinthExplorer, 1, DateTime.UtcNow);
        await ((IUnitOfWork)firstContext).SaveChangesAsync();

        var secondSave = () => ((IUnitOfWork)secondContext).SaveChangesAsync();

        await secondSave.Should().ThrowAsync<DomainException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Lobbies.Where(lobby => lobby.Members.Any(member => member.ExplorerId == WellKnownUsers.NinthExplorer)).ToList()
            .Should().ContainSingle().Which.Id.Should().Be(firstLobbyId);
    }

    [Fact]
    public async Task Countdown_started_while_a_player_was_leaving_is_not_stored()
    {
        var lobbyId = LobbySeed.StartableLobbyOpenedBySixthExplorer.Id;
        using var leavingContext = Factory.CreateContext<GamesDbContext>();
        using var startingContext = Factory.CreateContext<GamesDbContext>();
        var readByLeaving = leavingContext.Lobbies.Single(lobby => lobby.Id == lobbyId);
        var readByStarting = startingContext.Lobbies.Single(lobby => lobby.Id == lobbyId);
        readByLeaving.Leave(WellKnownUsers.SeventhExplorer, DateTime.UtcNow);
        readByStarting.Start(WellKnownUsers.SixthExplorer, DateTime.UtcNow);
        await ((IUnitOfWork)leavingContext).SaveChangesAsync();

        var start = () => ((IUnitOfWork)startingContext).SaveChangesAsync();

        await start.Should().ThrowAsync<DomainException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Lobbies.Single(lobby => lobby.Id == lobbyId)
            .StateAt(DateTime.UtcNow).Should().Be(LobbyState.Waiting);
    }

    [Fact]
    public async Task Of_two_lobbies_opened_for_the_same_competition_at_the_same_time_only_the_first_is_stored()
    {
        var existing = LobbySeed.ExpiredLobbyOpenedByEighthExplorer;
        using var context = Factory.CreateContext<GamesDbContext>();
        context.Lobbies.Add(new Lobby(existing.CompetitionId, existing.Number, WellKnownUsers.NinthExplorer,
            CompetitionSeed.ActiveTeamRace.Limits, existing.MinTeamSize, existing.MaxDuration, DateTime.UtcNow));

        var save = () => ((IUnitOfWork)context).SaveChangesAsync();

        await save.Should().ThrowAsync<DomainException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Lobbies.Where(lobby => lobby.CompetitionId == existing.CompetitionId).ToList()
            .Should().ContainSingle().Which.Id.Should().Be(existing.Id);
    }
}
