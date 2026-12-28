using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ThematicChallengeAuthoring;
using Games.Domain.Chains;
using Games.Domain.ThematicChallenges;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ThematicChallengeAuthoring;

public class ThematicChallengeAuthoringCommandTests : BaseIntegrationTest
{
    public ThematicChallengeAuthoringCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_creates_a_draft_thematic_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateThematicChallengeDto("Nedelja u Subotici", "Secesija na svakom koraku.",
            PlaceKind.City, "Subotica", 400, "/api/media/images/subotica.jpg");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var thematicChallengeCountBefore = arrangeContext.ThematicChallenges.Count();

        var response = await client.PostAsJsonAsync("/api/games/thematic-challenges", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ThematicChallenges.Count().Should().Be(thematicChallengeCountBefore + 1);
        var stored = assertContext.ThematicChallenges.Single(thematicChallenge => thematicChallenge.Id == createdId);
        stored.Status.Should().Be(ThematicChallengeStatus.Draft);
        stored.Name.Should().Be("Nedelja u Subotici");
        stored.Description.Should().Be("Secesija na svakom koraku.");
        stored.Place.Should().Be(new Place(PlaceKind.City, "Subotica"));
        stored.ExperienceGained.Should().Be(400);
        stored.Image.Should().Be("/api/media/images/subotica.jpg");
    }

    [Fact]
    public async Task Anonymous_user_cannot_create_a_thematic_challenge()
    {
        var client = Factory.CreateClient();
        var request = new CreateThematicChallengeDto("Nedelja u Subotici", null, PlaceKind.City, "Subotica", 400, null);

        var response = await client.PostAsJsonAsync("/api/games/thematic-challenges", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_create_a_thematic_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new CreateThematicChallengeDto("Nedelja u Subotici", null, PlaceKind.City, "Subotica", 400, null);

        var response = await client.PostAsJsonAsync("/api/games/thematic-challenges", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_updates_a_draft_thematic_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var thematicChallengeId = ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id;
        var request = new UpdateThematicChallengeDto("Mesec Vojvodine", null, PlaceKind.Country, "Srbija", 1500, null);

        var response = await client.PutAsJsonAsync($"/api/games/thematic-challenges/{thematicChallengeId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ThematicChallenges.Single(thematicChallenge => thematicChallenge.Id == thematicChallengeId);
        stored.Name.Should().Be("Mesec Vojvodine");
        stored.Description.Should().BeNull();
        stored.Place.Should().Be(new Place(PlaceKind.Country, "Srbija"));
        stored.ExperienceGained.Should().Be(1500);
        stored.Image.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_update_a_thematic_challenge()
    {
        var client = Factory.CreateClient();
        var request = new UpdateThematicChallengeDto("Mesec Vojvodine", null, PlaceKind.Country, "Srbija", 1500, null);

        var response = await client.PutAsJsonAsync($"/api/games/thematic-challenges/{ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_update_a_thematic_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new UpdateThematicChallengeDto("Mesec Vojvodine", null, PlaceKind.Country, "Srbija", 1500, null);

        var response = await client.PutAsJsonAsync($"/api/games/thematic-challenges/{ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Deleted_thematic_challenge_disappears_together_with_every_challenge_in_its_chain()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var thematicChallengeId = ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id;
        var membership = new ChainMembership(ChainKind.ThematicChallenge, thematicChallengeId);
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var thematicChallengeCountBefore = arrangeContext.ThematicChallenges.Count();

        var response = await client.DeleteAsync($"/api/games/thematic-challenges/{thematicChallengeId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ThematicChallenges.Count().Should().Be(thematicChallengeCountBefore - 1);
        assertContext.ThematicChallenges.Should().NotContain(thematicChallenge => thematicChallenge.Id == thematicChallengeId);
        assertContext.Quizzes.Should().NotContain(quiz => quiz.ChainMembership == membership);
        assertContext.SocialChallenges.Should().NotContain(challenge => challenge.ChainMembership == membership);
        assertContext.LocationChallenges.Should().NotContain(challenge => challenge.ChainMembership == membership);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_thematic_challenge()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/games/thematic-challenges/{ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_delete_a_thematic_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/games/thematic-challenges/{ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Updating_a_missing_thematic_challenge_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var missingId = Guid.NewGuid();
        var request = new UpdateThematicChallengeDto("Mesec Vojvodine", null, PlaceKind.Country, "Srbija", 1500, null);

        var response = await client.PutAsJsonAsync($"/api/games/thematic-challenges/{missingId}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ThematicChallenges.Should().NotContain(thematicChallenge => thematicChallenge.Id == missingId);
    }

    [Fact]
    public async Task Deleting_a_missing_thematic_challenge_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var thematicChallengeCountBefore = arrangeContext.ThematicChallenges.Count();

        var response = await client.DeleteAsync($"/api/games/thematic-challenges/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ThematicChallenges.Count().Should().Be(thematicChallengeCountBefore);
    }
}
