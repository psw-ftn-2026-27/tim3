using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.CompetitionAuthoring;
using Games.Domain.Competitions;
using Games.Domain.Locations;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.CompetitionAuthoring;

public class CompetitionAuthoringCommandTests : BaseIntegrationTest
{
    public CompetitionAuthoringCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_creates_a_draft_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateCompetitionDto("Trka po tvrđavi", "Timovi se takmiče na Petrovaradinu.", CompetitionType.Team,
            700, 45.2517, 19.8634, 6, 4, 75);
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var competitionCountBefore = arrangeContext.Competitions.Count();

        var response = await client.PostAsJsonAsync("/api/games/competitions", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Count().Should().Be(competitionCountBefore + 1);
        var stored = assertContext.Competitions.Single(competition => competition.Id == createdId);
        stored.Status.Should().Be(CompetitionStatus.Draft);
        stored.Name.Should().Be("Trka po tvrđavi");
        stored.Description.Should().Be("Timovi se takmiče na Petrovaradinu.");
        stored.Type.Should().Be(CompetitionType.Team);
        stored.ExperienceGained.Should().Be(700);
        stored.GatheringLocation.Should().Be(new Location(45.2517, 19.8634));
        stored.MaxParticipants.Should().Be(6);
        stored.MaxTeamSize.Should().Be(4);
        stored.MaxDuration.Should().Be(TimeSpan.FromMinutes(75));
    }

    [Fact]
    public async Task Competition_without_a_gathering_location_is_not_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateCompetitionDto("Trka po tvrđavi", "Timovi se takmiče na Petrovaradinu.", CompetitionType.Team,
            700, null, null, 6, 4, 75);
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var competitionCountBefore = arrangeContext.Competitions.Count();

        var response = await client.PostAsJsonAsync("/api/games/competitions", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Count().Should().Be(competitionCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_create_a_competition()
    {
        var client = Factory.CreateClient();
        var request = new CreateCompetitionDto("Trka po tvrđavi", "Timovi se takmiče na Petrovaradinu.", CompetitionType.Team,
            700, 45.2517, 19.8634, 6, 4, 75);

        var response = await client.PostAsJsonAsync("/api/games/competitions", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_create_a_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new CreateCompetitionDto("Trka po tvrđavi", "Timovi se takmiče na Petrovaradinu.", CompetitionType.Team,
            700, 45.2517, 19.8634, 6, 4, 75);

        var response = await client.PostAsJsonAsync("/api/games/competitions", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_edits_a_draft_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.DraftTeamRaceWithChain.Id;
        var request = new EditCompetitionDto("Velika timska trka", "Novi opis trke.", 1000, 45.1600, 19.8700, 8, 4, 45);

        var response = await client.PutAsJsonAsync($"/api/games/competitions/{competitionId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.Competitions.Single(competition => competition.Id == competitionId);
        stored.Name.Should().Be("Velika timska trka");
        stored.Description.Should().Be("Novi opis trke.");
        stored.ExperienceGained.Should().Be(1000);
        stored.GatheringLocation.Should().Be(new Location(45.1600, 19.8700));
        stored.MaxParticipants.Should().Be(8);
        stored.MaxTeamSize.Should().Be(4);
        stored.MaxDuration.Should().Be(TimeSpan.FromMinutes(45));
    }

    [Fact]
    public async Task Competition_cannot_limit_a_team_to_fewer_members_than_its_chain_requires()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = CompetitionSeed.DraftTeamRaceWithChain;
        var request = new EditCompetitionDto("Velika timska trka", "Novi opis trke.", 1000, 45.1600, 19.8700, 8, 3, 45);

        var response = await client.PutAsJsonAsync($"/api/games/competitions/{seeded.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Single(competition => competition.Id == seeded.Id).Should().BeEquivalentTo(seeded);
    }

    [Fact]
    public async Task Editing_a_missing_competition_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var missingId = Guid.NewGuid();
        var request = new EditCompetitionDto("Velika timska trka", "Novi opis trke.", 1000, 45.1600, 19.8700, 8, 4, 45);

        var response = await client.PutAsJsonAsync($"/api/games/competitions/{missingId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Competitions.Should().NotContain(competition => competition.Id == missingId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_edit_a_competition()
    {
        var client = Factory.CreateClient();
        var request = new EditCompetitionDto("Velika timska trka", "Novi opis trke.", 1000, 45.1600, 19.8700, 8, 4, 45);

        var response = await client.PutAsJsonAsync($"/api/games/competitions/{CompetitionSeed.DraftTeamRaceWithChain.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_edit_a_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new EditCompetitionDto("Velika timska trka", "Novi opis trke.", 1000, 45.1600, 19.8700, 8, 4, 45);

        var response = await client.PutAsJsonAsync($"/api/games/competitions/{CompetitionSeed.DraftTeamRaceWithChain.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
