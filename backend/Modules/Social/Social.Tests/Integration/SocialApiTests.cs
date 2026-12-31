using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Social.Contracts;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration;

// Other modules reach Social only through ISocialApi, so the contract is tested the way
// they call it: resolved from the host's container, one call per test.
public class SocialApiTests : BaseIntegrationTest
{
    public SocialApiTests(SocialApiFactory factory) : base(factory)
    {
        Factory.Reseed<SocialDbContext>([.. ClubSeed.All, .. ClubActivitySeed.All, .. ProfileSeed.All]);
    }

    [Fact]
    public async Task A_club_with_outings_on_two_days_is_one_active_club_in_the_period_and_in_the_week()
    {
        var period = new DateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        var weekWithTwoWalkersOutings = new DateRange(new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 8));
        var weekWithoutOutings = new DateRange(new DateOnly(2026, 11, 9), new DateOnly(2026, 11, 15));
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();

        var counts = await socialApi.GetActiveClubCountsAsync([period, weekWithTwoWalkersOutings, weekWithoutOutings]);

        counts.Should().Equal(
            new ActiveClubCount(period, 2),
            new ActiveClubCount(weekWithTwoWalkersOutings, 1),
            new ActiveClubCount(weekWithoutOutings, 0));
    }

    [Fact]
    public async Task A_user_gets_each_club_they_belong_to_with_all_its_members_including_the_owner()
    {
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();

        var clubs = await socialApi.GetClubsOfUserAsync(WellKnownUsers.FourthExplorer);

        var clubIds = clubs.Select(club => club.ClubId).ToList();
        clubIds.Should().Contain(ClubSeed.CyclistsWithAMemberAndAPendingRequest.Id);
        clubIds.Should().Contain(ClubSeed.HistoriansWithAModeratorAMemberAndAPendingRequest.Id);
        clubIds.Should().NotContain(ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember.Id);
        clubIds.Should().NotContain(ClubSeed.PhotographersWithAPendingInvitation.Id);
        var historians = clubs.Single(club =>
            club.ClubId == ClubSeed.HistoriansWithAModeratorAMemberAndAPendingRequest.Id);
        historians.Name.Should().Be("Istoričari Srema");
        historians.MemberIds.Should().BeEquivalentTo(new[]
        {
            WellKnownUsers.SecondExplorer,
            WellKnownUsers.ThirdExplorer,
            WellKnownUsers.FourthExplorer
        });
    }

    [Fact]
    public async Task A_user_who_belongs_to_no_club_gets_an_empty_list()
    {
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();

        var clubs = await socialApi.GetClubsOfUserAsync(Guid.NewGuid());

        clubs.Should().BeEmpty();
    }

    [Fact]
    public async Task Requested_clubs_come_with_their_names_and_a_club_that_does_not_exist_is_omitted()
    {
        var hikers = ClubSeed.Hikers;
        var rowers = ClubSeed.RowersWithAMember;
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();

        var names = await socialApi.GetClubNamesAsync([hikers.Id, Guid.NewGuid(), rowers.Id]);

        names.Should().BeEquivalentTo(new[]
        {
            new ClubName(hikers.Id, hikers.Name),
            new ClubName(rowers.Id, rowers.Name)
        });
    }

    [Fact]
    public async Task A_club_requested_twice_is_returned_once()
    {
        var hikers = ClubSeed.Hikers;
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();

        var names = await socialApi.GetClubNamesAsync([hikers.Id, hikers.Id]);

        names.Should().Equal(new ClubName(hikers.Id, hikers.Name));
    }

    [Fact]
    public async Task All_follows_contain_every_following_and_no_unanswered_request()
    {
        var expected = ProfileSeed.All.SelectMany(profile =>
            profile.Following.Select(followedId => new UserFollow(profile.UserId, followedId)));
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();

        var follows = await socialApi.GetAllFollowsAsync();

        follows.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task All_club_memberships_contain_every_member_including_the_owner_and_no_former_member()
    {
        var expected = ClubSeed.All.SelectMany(club =>
            club.Members.Select(member => new UserClubMembership(club.Id, member.UserId)));
        var walkersId = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember.Id;
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();

        var memberships = await socialApi.GetAllClubMembershipsAsync();

        memberships.Should().BeEquivalentTo(expected);
        memberships.Should().Contain(new UserClubMembership(walkersId, WellKnownUsers.Explorer));
        memberships.Should().NotContain(new UserClubMembership(walkersId, WellKnownUsers.FourthExplorer));
    }
}
