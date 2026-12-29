using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.OutingCalendar;
using Social.Domain.ChronicleEntries;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.OutingCalendar;

public class OutingCalendarCommandTests : BaseIntegrationTest
{
    private static readonly DateOnly Today = ChronicleEntryDetails.TodayInSerbia();

    public OutingCalendarCommandTests(SocialApiFactory factory) : base(factory) { }

    private static string ParcelUrl(DateOnly day)
    {
        var outing = OutingSeed.WalkersOutingInThreeDays;
        return $"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/parcels/{day:yyyy-MM-dd}";
    }

    private static string DismissUrl()
    {
        var outing = OutingSeed.WalkersOutingInThreeDays;
        return $"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/invitation/dismiss";
    }

    [Fact]
    public async Task Member_opens_todays_parcel_and_the_participation_is_saved_with_the_parcel_opened()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsync($"{ParcelUrl(Today)}/open", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.OutingParticipations
            .Single(participation => participation.OutingId == OutingSeed.WalkersOutingInThreeDays.Id
                && participation.MemberId == WellKnownUsers.ThirdExplorer);
        stored.Progress.Single().Day.Should().Be(Today);
        stored.Progress.Single().IsOpened.Should().BeTrue();
    }

    [Fact]
    public async Task Opening_tomorrows_parcel_is_rejected_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var participationCountBefore = arrangeContext.OutingParticipations.Count();

        var response = await client.PostAsync($"{ParcelUrl(Today.AddDays(1))}/open", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.OutingParticipations.Count().Should().Be(participationCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_open_a_parcel()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"{ParcelUrl(Today)}/open", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_open_a_parcel()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"{ParcelUrl(Today)}/open", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task First_wrong_answer_of_a_member_is_not_correct_and_saves_a_new_participation_with_the_attempt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var participationCountBefore = arrangeContext.OutingParticipations.Count();

        var response = await client.PostAsJsonAsync($"{ParcelUrl(Today)}/answers", new SubmitAnswerDto("deset"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var outcome = await response.Content.ReadFromJsonAsync<AnswerOutcomeDto>(JsonOptions);
        outcome!.IsCorrect.Should().BeFalse();
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.OutingParticipations.Count().Should().Be(participationCountBefore + 1);
        var stored = assertContext.OutingParticipations
            .Single(participation => participation.OutingId == OutingSeed.WalkersOutingInThreeDays.Id
                && participation.MemberId == WellKnownUsers.ThirdExplorer);
        stored.Progress.Single().HasAttempted.Should().BeTrue();
        stored.Progress.Single().IsSolved.Should().BeFalse();
        stored.Progress.Single().WrongAttempts.Should().Be(1);
    }

    [Fact]
    public async Task Correct_answer_after_a_wrong_one_is_correct_and_changes_the_same_participation_keeping_both_attempts()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var participation = OutingParticipationSeed.SecondExplorerInWalkersOutingWithADismissedInvitationAndAWrongAnswer;
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var participationCountBefore = arrangeContext.OutingParticipations.Count();

        var response = await client.PostAsJsonAsync($"{ParcelUrl(Today)}/answers", new SubmitAnswerDto("Dvanaest"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var outcome = await response.Content.ReadFromJsonAsync<AnswerOutcomeDto>(JsonOptions);
        outcome!.IsCorrect.Should().BeTrue();
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.OutingParticipations.Count().Should().Be(participationCountBefore);
        var stored = assertContext.OutingParticipations.Single(existing => existing.Id == participation.Id);
        stored.Progress.Single().IsSolved.Should().BeTrue();
        stored.Progress.Single().WrongAttempts.Should().Be(1);
    }

    [Fact]
    public async Task Answer_of_a_user_who_is_not_a_member_is_rejected_as_a_missing_outing_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var participationCountBefore = arrangeContext.OutingParticipations.Count();

        var response = await client.PostAsJsonAsync($"{ParcelUrl(Today)}/answers", new SubmitAnswerDto("12"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.OutingParticipations.Count().Should().Be(participationCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_answer()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync($"{ParcelUrl(Today)}/answers", new SubmitAnswerDto("12"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_answer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync($"{ParcelUrl(Today)}/answers", new SubmitAnswerDto("12"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Member_dismisses_the_invitation_and_today_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsync(DismissUrl(), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.OutingParticipations
            .Single(participation => participation.OutingId == OutingSeed.WalkersOutingInThreeDays.Id
                && participation.MemberId == WellKnownUsers.ThirdExplorer);
        stored.InvitationDismissedOn.Should().Be(Today);
    }

    [Fact]
    public async Task Organizer_cannot_dismiss_the_invitation_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var participationCountBefore = arrangeContext.OutingParticipations.Count();

        var response = await client.PostAsync(DismissUrl(), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.OutingParticipations.Count().Should().Be(participationCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_dismiss_the_invitation()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(DismissUrl(), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_dismiss_the_invitation()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(DismissUrl(), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Answer_to_a_puzzle_that_is_already_solved_is_rejected_and_the_participation_does_not_change()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");
        var outing = OutingSeed.RowersOutingInThreeDays;
        var participation = OutingParticipationSeed.SeventhExplorerInRowersOutingWhoSolvedTodaysPuzzle;

        var response = await client.PostAsJsonAsync(
            $"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/parcels/{Today:yyyy-MM-dd}/answers", new SubmitAnswerDto("Dunav"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.OutingParticipations.Single(existing => existing.Id == participation.Id);
        stored.Progress.Single().IsSolved.Should().BeTrue();
        stored.Progress.Single().WrongAttempts.Should().Be(0);
    }
}
