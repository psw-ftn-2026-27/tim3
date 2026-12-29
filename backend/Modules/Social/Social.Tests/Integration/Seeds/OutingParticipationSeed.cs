using Shared.Tests;
using Social.Domain.ChronicleEntries;
using Social.Domain.OutingParticipations;

namespace Social.Tests.Integration.Seeds;

// In the Walkers outing, SecondExplorer, the moderator, dismissed the invitation today and answered
// today's puzzle wrongly once. ThirdExplorer, a regular member, has no participation.
// In the Walkers outing of last week, organized by SecondExplorer, ThirdExplorer solved the first puzzle
// after a wrong answer, solved the second and answered the third wrongly; Explorer, the owner, only opened
// the first gift; FourthExplorer, who has since left the club, solved every puzzle.
// In the Rowers outing, SeventhExplorer solved today's puzzle.
internal static class OutingParticipationSeed
{
    public static readonly OutingParticipation SecondExplorerInWalkersOutingWithADismissedInvitationAndAWrongAnswer;
    public static readonly OutingParticipation ThirdExplorerInLastWeeksWalkersOutingWithTwoSolvedAndTwoWrongAnswers;
    public static readonly OutingParticipation ExplorerInLastWeeksWalkersOutingWhoOnlyOpenedAGift;
    public static readonly OutingParticipation FormerMemberInLastWeeksWalkersOutingWhoSolvedEverything;
    public static readonly OutingParticipation SeventhExplorerInRowersOutingWhoSolvedTodaysPuzzle;

    static OutingParticipationSeed()
    {
        var today = ChronicleEntryDetails.TodayInSerbia();

        SecondExplorerInWalkersOutingWithADismissedInvitationAndAWrongAnswer = new(OutingSeed.WalkersOutingInThreeDays.Id, WellKnownUsers.SecondExplorer);
        SecondExplorerInWalkersOutingWithADismissedInvitationAndAWrongAnswer.DismissInvitation(today);
        SecondExplorerInWalkersOutingWithADismissedInvitationAndAWrongAnswer.RecordAnswer(today, false);

        var lastWeeksOuting = OutingSeed.WalkersOutingLastWeekAwaitingWrapUp;

        ThirdExplorerInLastWeeksWalkersOutingWithTwoSolvedAndTwoWrongAnswers = new(lastWeeksOuting.Id, WellKnownUsers.ThirdExplorer);
        ThirdExplorerInLastWeeksWalkersOutingWithTwoSolvedAndTwoWrongAnswers.RecordAnswer(today.AddDays(-10), false);
        ThirdExplorerInLastWeeksWalkersOutingWithTwoSolvedAndTwoWrongAnswers.RecordAnswer(today.AddDays(-10), true);
        ThirdExplorerInLastWeeksWalkersOutingWithTwoSolvedAndTwoWrongAnswers.RecordAnswer(today.AddDays(-9), true);
        ThirdExplorerInLastWeeksWalkersOutingWithTwoSolvedAndTwoWrongAnswers.RecordAnswer(today.AddDays(-8), false);

        ExplorerInLastWeeksWalkersOutingWhoOnlyOpenedAGift = new(lastWeeksOuting.Id, WellKnownUsers.Explorer);
        ExplorerInLastWeeksWalkersOutingWhoOnlyOpenedAGift.OpenParcel(today.AddDays(-10));

        FormerMemberInLastWeeksWalkersOutingWhoSolvedEverything = new(lastWeeksOuting.Id, WellKnownUsers.FourthExplorer);
        FormerMemberInLastWeeksWalkersOutingWhoSolvedEverything.RecordAnswer(today.AddDays(-10), true);
        FormerMemberInLastWeeksWalkersOutingWhoSolvedEverything.RecordAnswer(today.AddDays(-9), true);
        FormerMemberInLastWeeksWalkersOutingWhoSolvedEverything.RecordAnswer(today.AddDays(-8), true);

        SeventhExplorerInRowersOutingWhoSolvedTodaysPuzzle = new(OutingSeed.RowersOutingInThreeDays.Id, WellKnownUsers.SeventhExplorer);
        SeventhExplorerInRowersOutingWhoSolvedTodaysPuzzle.RecordAnswer(today, true);
    }

    public static OutingParticipation[] All =>
    [
        SecondExplorerInWalkersOutingWithADismissedInvitationAndAWrongAnswer,
        ThirdExplorerInLastWeeksWalkersOutingWithTwoSolvedAndTwoWrongAnswers,
        ExplorerInLastWeeksWalkersOutingWhoOnlyOpenedAGift,
        FormerMemberInLastWeeksWalkersOutingWhoSolvedEverything,
        SeventhExplorerInRowersOutingWhoSolvedTodaysPuzzle
    ];
}
