using System.Net.Http.Json;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Social.Application.ClubManagement;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ClubManagement;

public class ClubManagementQueryTests : BaseIntegrationTest
{
    public ClubManagementQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Every_user_sees_all_seeded_clubs()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var clubs = await client.GetFromJsonAsync<PageResult<ClubDto>>("/api/social/clubs", JsonOptions);

        clubs!.TotalCount.Should().Be(ClubSeed.All.Length);
        clubs.Items.Select(club => club.Id).Should().BeEquivalentTo(ClubSeed.All.Select(club => club.Id));
        clubs.Items.Should().Contain(club => club.Id == ClubSeed.FortressLovers.Id
            && club.OwnerId == WellKnownUsers.SecondExplorer
            && club.Images.Count == ClubSeed.FortressLovers.Images.Count);
    }

    [Fact]
    public async Task Clubs_of_the_user_come_first_and_are_marked_as_theirs()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var memberClubIds = ClubSeed.All
            .Where(club => club.Members.Any(member => member.UserId == WellKnownUsers.Explorer))
            .Select(club => club.Id)
            .ToList();

        var clubs = await client.GetFromJsonAsync<PageResult<ClubDto>>("/api/social/clubs", JsonOptions);

        memberClubIds.Should().NotBeEmpty();
        clubs!.Items.Take(memberClubIds.Count).Select(club => club.Id).Should().BeEquivalentTo(memberClubIds);
        clubs.Items.Should().OnlyContain(club => club.IsMember == memberClubIds.Contains(club.Id));
    }

    [Fact]
    public async Task First_page_of_clubs_holds_the_clubs_of_the_user()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var memberClubIds = ClubSeed.All
            .Where(club => club.Members.Any(member => member.UserId == WellKnownUsers.Explorer))
            .Select(club => club.Id)
            .ToList();

        var clubs = await client.GetFromJsonAsync<PageResult<ClubDto>>(
            $"/api/social/clubs?page=1&pageSize={memberClubIds.Count}", JsonOptions);

        clubs!.Items.Select(club => club.Id).Should().BeEquivalentTo(memberClubIds);
        clubs.TotalCount.Should().Be(ClubSeed.All.Length);
    }
}
