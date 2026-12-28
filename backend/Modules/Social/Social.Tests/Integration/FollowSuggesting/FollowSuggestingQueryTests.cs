using System.Net.Http.Json;
using FluentAssertions;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Shared.Tests;
using Social.Application.FollowSuggesting;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.FollowSuggesting;

public class FollowSuggestingQueryTests : BaseIntegrationTest
{
    public FollowSuggestingQueryTests(SocialApiFactory factory) : base(factory)
    {
        Factory.Reseed<IdentityModuleDbContext>([.. IdentitySeed.All, .. SuggestedUserSeed.All]);
    }

    [Fact]
    public async Task User_gets_the_five_most_linked_people_without_those_who_must_not_be_suggested()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var suggestions = await client.GetFromJsonAsync<FollowSuggestionsDto>(
            "/api/social/follow-suggestions", JsonOptions);

        suggestions!.IsAvailable.Should().BeTrue();
        suggestions.Suggestions.Select(suggestion => suggestion.UserId).Should().Equal(
            WellKnownUsers.NinthExplorer,
            WellKnownUsers.EighthExplorer,
            WellKnownUsers.SeventhExplorer,
            WellKnownUsers.SixthExplorer,
            WellKnownUsers.FifthExplorer);
        suggestions.Suggestions[0].Should().BeEquivalentTo(
            new FollowSuggestionDto(WellKnownUsers.NinthExplorer, "ninth.explorer", true, 6, []));
    }

    [Fact]
    public async Task Club_the_user_has_left_is_not_a_reason_for_a_suggestion()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var suggestions = await client.GetFromJsonAsync<FollowSuggestionsDto>(
            "/api/social/follow-suggestions", JsonOptions);

        var suggestion = suggestions!.Suggestions.Should().ContainSingle().Subject;
        suggestion.UserId.Should().Be(WellKnownUsers.Explorer);
        suggestion.SharedClubNames.Should().Equal(ClubSeed.CyclistsWithAMemberAndAPendingRequest.Name);
    }

    [Fact]
    public async Task User_is_told_that_suggestions_are_unavailable_when_the_graph_is_unavailable()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var suggestions = await client.GetFromJsonAsync<FollowSuggestionsDto>(
            "/api/social/follow-suggestions", JsonOptions);

        suggestions!.IsAvailable.Should().BeFalse();
        suggestions.Suggestions.Should().BeEmpty();
    }
}
