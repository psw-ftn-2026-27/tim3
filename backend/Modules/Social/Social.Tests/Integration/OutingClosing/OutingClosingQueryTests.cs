using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.OutingClosing;
using Social.Domain.OutingParticipations;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.OutingClosing;

public class OutingClosingQueryTests : BaseIntegrationTest
{
    public OutingClosingQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Owner_gets_the_statistics_derived_from_the_saved_participations_and_the_members_who_took_part()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        var outing = OutingSeed.WalkersOutingLastWeekAwaitingWrapUp;
        var expected = OutingAnalysis.Analyze(club, outing,
            OutingParticipationSeed.All.Where(participation => participation.OutingId == outing.Id).ToList());

        var wrapUp = await client.GetFromJsonAsync<OutingWrapUpDto>($"/api/social/clubs/{club.Id}/outings/{outing.Id}/wrap-up", JsonOptions);

        wrapUp!.Title.Should().Be(outing.Details.Title);
        wrapUp.Destination.Should().Be(outing.Details.Destination);
        wrapUp.GiftCount.Should().Be(outing.Parcels.Count);
        wrapUp.IsRecorded.Should().BeFalse();
        wrapUp.Statistics.ParticipantCount.Should().Be(expected.ParticipantCount);
        wrapUp.Statistics.ParticipationShare.Should().Be(expected.ParticipationShare);
        wrapUp.Statistics.SolvedAllCount.Should().Be(expected.SolvedAllCount);
        wrapUp.Statistics.AverageSolved.Should().Be(expected.AverageSolved);
        wrapUp.Statistics.HardestPuzzle!.Day.Should().Be(expected.HardestPuzzle!.Day);
        wrapUp.Statistics.HardestPuzzle.Text.Should().Be(outing.Parcels.Single(parcel => parcel.Day == expected.HardestPuzzle.Day).Puzzle.Text);
        wrapUp.Statistics.TopSolvers.Select(solver => solver.UserId).Should().Equal(expected.TopSolvers.Select(solver => solver.MemberId));
        wrapUp.Members.Select(member => member.UserId).Should().BeEquivalentTo(club.Members.Select(member => member.UserId));
        wrapUp.Members.Where(member => member.HasParticipated).Select(member => member.UserId).Should().BeEquivalentTo(expected.ParticipantIds);
    }

    [Fact]
    public async Task Regular_member_does_not_get_the_statistics_of_the_outing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var outing = OutingSeed.WalkersOutingLastWeekAwaitingWrapUp;

        var response = await client.GetAsync($"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/wrap-up");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Owner_sees_the_past_outing_without_an_entry_as_awaiting_its_wrap_up_but_not_the_cancelled_or_the_recorded_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;

        var awaiting = await client.GetFromJsonAsync<List<AwaitingOutingDto>>($"/api/social/clubs/{club.Id}/outings/awaiting-wrap-up", JsonOptions);

        var awaitingIds = awaiting!.Select(outing => outing.Id).ToList();
        awaitingIds.Should().Contain(OutingSeed.WalkersOutingLastWeekAwaitingWrapUp.Id);
        awaitingIds.Should().NotContain(OutingSeed.WalkersOutingLastMonthCancelled.Id);
        awaitingIds.Should().NotContain(OutingSeed.WalkersOutingTwoWeeksAgoInTheChronicle.Id);
    }

    [Fact]
    public async Task Regular_member_gets_no_outings_awaiting_their_wrap_up()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;

        var awaiting = await client.GetFromJsonAsync<List<AwaitingOutingDto>>($"/api/social/clubs/{club.Id}/outings/awaiting-wrap-up", JsonOptions);

        awaiting.Should().BeEmpty();
    }
}
