using System.Net;
using FluentAssertions;
using Games.Domain.Chains;
using Games.Domain.Competitions;
using Games.Domain.Lobbies;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallenges;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.CompetitionLifecycle;

public class CompetitionLifecycleCommandTests : BaseIntegrationTest
{
    public CompetitionLifecycleCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Published_individual_competition_is_stored_as_active_with_every_quiz_in_its_chain_published()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.DraftIndividualRaceWithPublishableChain.Id;

        var response = await client.PostAsync($"/api/games/competitions/{competitionId}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == competitionId)
            .Status.Should().Be(CompetitionStatus.Active);
        assertContext.Quizzes.Single(challenge => challenge.Id == QuizSeed.DraftPublishableRaceChainTownHallQuiz.Id)
            .Status.Should().Be(QuizStatus.Published);
        assertContext.Quizzes.Single(challenge => challenge.Id == QuizSeed.DraftPublishableRaceChainTheatreQuiz.Id)
            .Status.Should().Be(QuizStatus.Published);
    }

    [Fact]
    public async Task Published_team_competition_is_stored_as_active_with_its_social_challenge_published()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.DraftTeamRaceWithChain.Id;

        var response = await client.PostAsync($"/api/games/competitions/{competitionId}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == competitionId)
            .Status.Should().Be(CompetitionStatus.Active);
        assertContext.SocialChallenges.Single(challenge => challenge.Id == SocialChallengeSeed.DraftTeamRaceChainGatheringOfFour.Id)
            .Status.Should().Be(SocialChallengeStatus.Published);
    }

    [Fact]
    public async Task Competition_rejected_because_of_a_chained_challenge_stores_neither_itself_nor_its_chain_as_published()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.DraftTeamRaceWithUnpublishableChain.Id;

        var response = await client.PostAsync($"/api/games/competitions/{competitionId}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == competitionId)
            .Status.Should().Be(CompetitionStatus.Draft);
        assertContext.SocialChallenges.Single(challenge => challenge.Id == SocialChallengeSeed.DraftUnpublishableRaceChainGatheringAtTheTower.Id)
            .Status.Should().Be(SocialChallengeStatus.Draft);
        assertContext.SocialChallenges.Single(challenge => challenge.Id == SocialChallengeSeed.DraftUnpublishableRaceChainGatheringWithoutLocation.Id)
            .Status.Should().Be(SocialChallengeStatus.Draft);
    }

    [Fact]
    public async Task Publishing_a_missing_competition_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var statusesBefore = arrangeContext.Competitions.Select(competition => new { competition.Id, competition.Status }).ToList();

        var response = await client.PostAsync($"/api/games/competitions/{Guid.NewGuid()}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Select(competition => new { competition.Id, competition.Status }).ToList()
            .Should().BeEquivalentTo(statusesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_publish_a_competition()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.DraftTeamRaceWithChain.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_publish_a_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.DraftTeamRaceWithChain.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_retires_an_active_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.ActiveTeamRace.Id;

        var response = await client.PostAsync($"/api/games/competitions/{competitionId}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == competitionId)
            .Status.Should().Be(CompetitionStatus.Retired);
    }

    [Fact]
    public async Task Retired_competition_is_stored_together_with_its_closed_lobby()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.ActiveTeamRaceWithLobby.Id;

        var response = await client.PostAsync($"/api/games/competitions/{competitionId}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == competitionId)
            .Status.Should().Be(CompetitionStatus.Retired);
        assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id)
            .StateAt(DateTime.UtcNow).Should().Be(LobbyState.Closed);
    }

    [Fact]
    public async Task Draft_competition_cannot_be_retired()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.DraftTeamRaceWithChain.Id;

        var response = await client.PostAsync($"/api/games/competitions/{competitionId}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == competitionId)
            .Status.Should().Be(CompetitionStatus.Draft);
    }

    [Fact]
    public async Task Retiring_a_missing_competition_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var statusesBefore = arrangeContext.Competitions.Select(competition => new { competition.Id, competition.Status }).ToList();

        var response = await client.PostAsync($"/api/games/competitions/{Guid.NewGuid()}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Select(competition => new { competition.Id, competition.Status }).ToList()
            .Should().BeEquivalentTo(statusesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_retire_a_competition()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.ActiveTeamRace.Id}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_retire_a_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.ActiveTeamRace.Id}/retire", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_reactivates_a_retired_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.RetiredTeamRace.Id;

        var response = await client.PostAsync($"/api/games/competitions/{competitionId}/reactivate", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == competitionId)
            .Status.Should().Be(CompetitionStatus.Active);
    }

    [Fact]
    public async Task Draft_competition_cannot_be_reactivated()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.DraftTeamRaceWithChain.Id;

        var response = await client.PostAsync($"/api/games/competitions/{competitionId}/reactivate", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == competitionId)
            .Status.Should().Be(CompetitionStatus.Draft);
    }

    [Fact]
    public async Task Reactivating_a_missing_competition_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var statusesBefore = arrangeContext.Competitions.Select(competition => new { competition.Id, competition.Status }).ToList();

        var response = await client.PostAsync($"/api/games/competitions/{Guid.NewGuid()}/reactivate", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Select(competition => new { competition.Id, competition.Status }).ToList()
            .Should().BeEquivalentTo(statusesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_reactivate_a_competition()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.RetiredTeamRace.Id}/reactivate", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_reactivate_a_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.RetiredTeamRace.Id}/reactivate", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_archives_a_retired_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.RetiredTeamRace.Id;

        var response = await client.PostAsync($"/api/games/competitions/{competitionId}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == competitionId)
            .Status.Should().Be(CompetitionStatus.Archived);
    }

    [Fact]
    public async Task Active_competition_cannot_be_archived()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.ActiveTeamRace.Id;

        var response = await client.PostAsync($"/api/games/competitions/{competitionId}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == competitionId)
            .Status.Should().Be(CompetitionStatus.Active);
    }

    [Fact]
    public async Task Archiving_a_missing_competition_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var statusesBefore = arrangeContext.Competitions.Select(competition => new { competition.Id, competition.Status }).ToList();

        var response = await client.PostAsync($"/api/games/competitions/{Guid.NewGuid()}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Select(competition => new { competition.Id, competition.Status }).ToList()
            .Should().BeEquivalentTo(statusesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_archive_a_competition()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.RetiredTeamRace.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_archive_a_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.RetiredTeamRace.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Deleted_individual_competition_disappears_together_with_its_quiz_and_location_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.DraftIndividualRaceWithChain.Id;
        var membership = new ChainMembership(ChainKind.Competition, competitionId);
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var competitionCountBefore = arrangeContext.Competitions.Count();

        var response = await client.DeleteAsync($"/api/games/competitions/{competitionId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Count().Should().Be(competitionCountBefore - 1);
        assertContext.Competitions.Should().NotContain(competition => competition.Id == competitionId);
        assertContext.Quizzes.Should().NotContain(quiz => quiz.ChainMembership == membership);
        assertContext.SocialChallenges.Should().NotContain(challenge => challenge.ChainMembership == membership);
        assertContext.LocationChallenges.Should().NotContain(challenge => challenge.ChainMembership == membership);
    }

    [Fact]
    public async Task Deleted_team_competition_disappears_together_with_its_social_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.DraftTeamRaceWithChain.Id;
        var membership = new ChainMembership(ChainKind.Competition, competitionId);
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var competitionCountBefore = arrangeContext.Competitions.Count();

        var response = await client.DeleteAsync($"/api/games/competitions/{competitionId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Count().Should().Be(competitionCountBefore - 1);
        assertContext.Competitions.Should().NotContain(competition => competition.Id == competitionId);
        assertContext.Quizzes.Should().NotContain(quiz => quiz.ChainMembership == membership);
        assertContext.SocialChallenges.Should().NotContain(challenge => challenge.ChainMembership == membership);
        assertContext.LocationChallenges.Should().NotContain(challenge => challenge.ChainMembership == membership);
    }

    [Fact]
    public async Task Active_competition_cannot_be_deleted()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.ActiveTeamRace.Id;

        var response = await client.DeleteAsync($"/api/games/competitions/{competitionId}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == competitionId)
            .Status.Should().Be(CompetitionStatus.Active);
    }

    [Fact]
    public async Task Deleting_a_missing_competition_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var statusesBefore = arrangeContext.Competitions.Select(competition => new { competition.Id, competition.Status }).ToList();

        var response = await client.DeleteAsync($"/api/games/competitions/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Select(competition => new { competition.Id, competition.Status }).ToList()
            .Should().BeEquivalentTo(statusesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_competition()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/games/competitions/{CompetitionSeed.DraftTeamRaceWithChain.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_delete_a_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/games/competitions/{CompetitionSeed.DraftTeamRaceWithChain.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
