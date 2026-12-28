using Shared.Tests;
using Social.Domain.ChronicleEntries;
using Social.Domain.OutingParticipations;

namespace Social.Tests.Integration.Seeds;

// In the Walkers outing, SecondExplorer, the moderator, dismissed the invitation today and answered
// today's puzzle wrongly once. ThirdExplorer, a regular member, has no participation.
internal static class OutingParticipationSeed
{
    public static readonly OutingParticipation SecondExplorerInWalkersOutingWithADismissedInvitationAndAWrongAnswer;

    static OutingParticipationSeed()
    {
        var today = ChronicleEntryDetails.TodayInSerbia();

        SecondExplorerInWalkersOutingWithADismissedInvitationAndAWrongAnswer = new(OutingSeed.WalkersOutingInThreeDays.Id, WellKnownUsers.SecondExplorer);
        SecondExplorerInWalkersOutingWithADismissedInvitationAndAWrongAnswer.DismissInvitation(today);
        SecondExplorerInWalkersOutingWithADismissedInvitationAndAWrongAnswer.RecordAnswer(today, false);
    }

    public static OutingParticipation[] All => [SecondExplorerInWalkersOutingWithADismissedInvitationAndAWrongAnswer];
}
