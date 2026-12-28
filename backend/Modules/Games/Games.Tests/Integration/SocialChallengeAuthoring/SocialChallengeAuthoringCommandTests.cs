using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.Chains;
using Games.Application.SocialChallengeAuthoring;
using Games.Domain.Chains;
using Games.Domain.Locations;
using Games.Domain.SocialChallenges;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.SocialChallengeAuthoring;

public class SocialChallengeAuthoringCommandTests : BaseIntegrationTest
{
    public SocialChallengeAuthoringCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_creates_a_draft_social_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateSocialChallengeDto("Jutro na keju", new TimeOnly(7, 0), new TimeOnly(9, 0), 4, 5, 150, "Dobro jutro, ekipo!", 45.2522, 19.8622);
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var challengeCountBefore = arrangeContext.SocialChallenges.Count();

        var response = await client.PostAsJsonAsync("/api/games/social-challenges", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var created = await response.Content.ReadFromJsonAsync<SocialChallengeDto>(JsonOptions);
        created!.Status.Should().Be(SocialChallengeStatus.Draft);
        created.Name.Should().Be("Jutro na keju");
        created.Latitude.Should().Be(45.2522);
        created.Longitude.Should().Be(19.8622);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallenges.Count().Should().Be(challengeCountBefore + 1);
        var stored = assertContext.SocialChallenges.Single(challenge => challenge.Id == created.Id);
        stored.Status.Should().Be(SocialChallengeStatus.Draft);
        stored.ActivePeriod.Should().Be(new ActivePeriod(new TimeOnly(7, 0), new TimeOnly(9, 0)));
        stored.Gathering.PeopleRequired.Should().Be(4);
        stored.Location.Should().Be(new Location(45.2522, 19.8622));
    }

    [Fact]
    public async Task Social_challenge_created_for_a_thematic_challenge_is_stored_in_its_chain()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var thematicChallengeId = ThematicChallengeSeed.DraftSerbiaMonthWithoutChain.Id;
        var request = new CreateSocialChallengeDto("Sabor u Guči", new TimeOnly(12, 0), new TimeOnly(14, 0), 4, 5, 150, "Živeli!", 43.7766, 20.2330, new ChainMembershipDto(ChainKind.ThematicChallenge, thematicChallengeId));

        var response = await client.PostAsJsonAsync("/api/games/social-challenges", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var created = await response.Content.ReadFromJsonAsync<SocialChallengeDto>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.SocialChallenges.Single(challenge => challenge.Id == created!.Id);
        stored.ChainMembership.Should().Be(new ChainMembership(ChainKind.ThematicChallenge, thematicChallengeId));
    }

    [Fact]
    public async Task Social_challenge_for_a_missing_thematic_challenge_is_not_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateSocialChallengeDto("Sabor u Guči", new TimeOnly(12, 0), new TimeOnly(14, 0), 4, 5, 150, "Živeli!", 43.7766, 20.2330, new ChainMembershipDto(ChainKind.ThematicChallenge, Guid.NewGuid()));
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var challengeCountBefore = arrangeContext.SocialChallenges.Count();

        var response = await client.PostAsJsonAsync("/api/games/social-challenges", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallenges.Count().Should().Be(challengeCountBefore);
    }

    [Fact]
    public async Task Social_challenge_created_for_a_competition_is_stored_in_its_chain()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var competitionId = CompetitionSeed.DraftTeamRaceWithChain.Id;
        var request = new CreateSocialChallengeDto("Okupljanje na Stražilovu", new TimeOnly(12, 0), new TimeOnly(14, 0), 5, 10, 0, "Bravo, time!", 45.1690, 19.9130, new ChainMembershipDto(ChainKind.Competition, competitionId));

        var response = await client.PostAsJsonAsync("/api/games/social-challenges", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var created = await response.Content.ReadFromJsonAsync<SocialChallengeDto>(JsonOptions);
        created!.ChainMembership.Should().Be(new ChainMembershipDto(ChainKind.Competition, competitionId));
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.SocialChallenges.Single(challenge => challenge.Id == created.Id);
        stored.ChainMembership.Should().Be(new ChainMembership(ChainKind.Competition, competitionId));
    }

    [Fact]
    public async Task Social_challenge_for_a_missing_competition_is_not_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateSocialChallengeDto("Okupljanje na Stražilovu", new TimeOnly(12, 0), new TimeOnly(14, 0), 5, 10, 0, "Bravo, time!", 45.1690, 19.9130, new ChainMembershipDto(ChainKind.Competition, Guid.NewGuid()));
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var challengeCountBefore = arrangeContext.SocialChallenges.Count();

        var response = await client.PostAsJsonAsync("/api/games/social-challenges", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallenges.Count().Should().Be(challengeCountBefore);
    }

    [Fact]
    public async Task Invalid_social_challenge_is_not_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateSocialChallengeDto("Gužva na trgu", new TimeOnly(12, 0), new TimeOnly(13, 0), 71, 15, 150, "Uspeli ste!", 45.2551, 19.8452);
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var challengeCountBefore = arrangeContext.SocialChallenges.Count();

        var response = await client.PostAsJsonAsync("/api/games/social-challenges", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallenges.Count().Should().Be(challengeCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_create_a_social_challenge()
    {
        var client = Factory.CreateClient();
        var request = new CreateSocialChallengeDto("Jutro na keju", new TimeOnly(7, 0), new TimeOnly(9, 0), 4, 5, 150, "Dobro jutro, ekipo!", 45.2522, 19.8622);

        var response = await client.PostAsJsonAsync("/api/games/social-challenges", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_create_a_social_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new CreateSocialChallengeDto("Jutro na keju", new TimeOnly(7, 0), new TimeOnly(9, 0), 4, 5, 150, "Dobro jutro, ekipo!", 45.2522, 19.8622);

        var response = await client.PostAsJsonAsync("/api/games/social-challenges", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_updates_a_draft_social_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new UpdateSocialChallengeDto("Zalazak na bedemu", new TimeOnly(19, 0), new TimeOnly(21, 0), 8, 12, 500, "Zalazak je vaš!", 45.2530, 19.8630);

        var response = await client.PutAsJsonAsync($"/api/games/social-challenges/{SocialChallengeSeed.SunsetOnTheFortress.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.SocialChallenges.Single(challenge => challenge.Id == SocialChallengeSeed.SunsetOnTheFortress.Id);
        stored.Name.Should().Be("Zalazak na bedemu");
        stored.ActivePeriod.Should().Be(new ActivePeriod(new TimeOnly(19, 0), new TimeOnly(21, 0)));
        stored.Gathering.PeopleRequired.Should().Be(8);
        stored.Gathering.Radius.Should().Be(12);
        stored.Completion.ExperienceGained.Should().Be(500);
        stored.Completion.EndMessage.Should().Be("Zalazak je vaš!");
        stored.Location.Should().Be(new Location(45.2530, 19.8630));
    }

    [Fact]
    public async Task Administrator_removes_the_location_from_a_draft_social_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = SocialChallengeSeed.SunsetOnTheFortress;
        var request = new UpdateSocialChallengeDto(seeded.Name, seeded.ActivePeriod.Start, seeded.ActivePeriod.End,
            seeded.Gathering.PeopleRequired, seeded.Gathering.Radius, seeded.Completion.ExperienceGained, seeded.Completion.EndMessage, null, null);

        var response = await client.PutAsJsonAsync($"/api/games/social-challenges/{seeded.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.SocialChallenges.Single(challenge => challenge.Id == seeded.Id);
        stored.Location.Should().BeNull();
    }

    [Fact]
    public async Task Social_challenge_from_a_competition_cannot_require_more_people_than_a_team_has()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = SocialChallengeSeed.DraftTeamRaceChainGatheringOfFour;
        var request = new UpdateSocialChallengeDto("Preveliko okupljanje", new TimeOnly(19, 0), new TimeOnly(21, 0), 6, 12, 500, "Kraj.", 45.2530, 19.8630);

        var response = await client.PutAsJsonAsync($"/api/games/social-challenges/{seeded.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallenges.Single(challenge => challenge.Id == seeded.Id).Should().BeEquivalentTo(seeded);
    }

    [Fact]
    public async Task Updating_an_unknown_social_challenge_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new UpdateSocialChallengeDto("Nepostojeći izazov", new TimeOnly(19, 0), new TimeOnly(21, 0), 8, 12, 500, "Kraj.", 45.2530, 19.8630);
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var challengeCountBefore = arrangeContext.SocialChallenges.Count();

        var response = await client.PutAsJsonAsync($"/api/games/social-challenges/{Guid.NewGuid()}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallenges.Count().Should().Be(challengeCountBefore);
        assertContext.SocialChallenges.Should().NotContain(challenge => challenge.Name == "Nepostojeći izazov");
    }

    [Fact]
    public async Task Anonymous_user_cannot_update_a_social_challenge()
    {
        var client = Factory.CreateClient();
        var request = new UpdateSocialChallengeDto("Zalazak na bedemu", new TimeOnly(19, 0), new TimeOnly(21, 0), 8, 12, 500, "Zalazak je vaš!", 45.2530, 19.8630);

        var response = await client.PutAsJsonAsync($"/api/games/social-challenges/{SocialChallengeSeed.SunsetOnTheFortress.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_update_a_social_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new UpdateSocialChallengeDto("Zalazak na bedemu", new TimeOnly(19, 0), new TimeOnly(21, 0), 8, 12, 500, "Zalazak je vaš!", 45.2530, 19.8630);

        var response = await client.PutAsJsonAsync($"/api/games/social-challenges/{SocialChallengeSeed.SunsetOnTheFortress.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
