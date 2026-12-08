using System.Net.Http.Json;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Social.Application.ClubChronicle;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ClubChronicle;

public class ClubChronicleQueryTests : BaseIntegrationTest
{
    public ClubChronicleQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Chronicle_shows_the_seeded_entries_from_the_newest_to_the_oldest_outing_even_to_a_user_who_is_not_a_member()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        var expectedIds = ChronicleSeed.All
            .Where(entry => entry.ClubId == club.Id)
            .OrderByDescending(entry => entry.OutingDate)
            .Select(entry => entry.Id);

        var chronicle = await client.GetFromJsonAsync<PageResult<ChronicleEntryDto>>($"/api/social/clubs/{club.Id}/chronicle", JsonOptions);

        chronicle!.Items.Select(entry => entry.Id).Should().Equal(expectedIds);
    }

    [Fact]
    public async Task Entry_for_editing_lists_a_former_member_as_a_participant_with_their_display_name()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var entry = await client.GetFromJsonAsync<ChronicleEntryDto>($"/api/social/clubs/{seeded.ClubId}/chronicle/{seeded.Id}", JsonOptions);

        entry!.Participants.Select(participant => participant.UserId).Should().BeEquivalentTo(seeded.ParticipantIds);
        entry.Participants.Should().Contain(participant => participant.UserId == WellKnownUsers.FourthExplorer
            && participant.DisplayName == "fourth.explorer");
    }
}
