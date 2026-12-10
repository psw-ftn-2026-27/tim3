using Games.Domain.ExplorerExperiences;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class ExplorerExperienceSeed
{
    public static readonly ExplorerExperience SecondExplorerWithSavedTotal;
    public static readonly ExplorerExperience SixthExplorerWithSavedTotal;

    static ExplorerExperienceSeed()
    {
        SecondExplorerWithSavedTotal = new(WellKnownUsers.SecondExplorer, 2500);
        // The sixth explorer's saved total equals the sum of the XP their seeded participations brought,
        // so their total matches their XP history.
        SixthExplorerWithSavedTotal = new(WellKnownUsers.SixthExplorer,
            LocationChallengeParticipationSeed.SixthExplorerSolvedTheFortress.ExperienceGained!.Value
            + LocationChallengeParticipationSeed.SixthExplorerSolvedTheOldTown.ExperienceGained!.Value
            + SocialChallengeExecutionSeed.NoonOnTheSquareSolvedBySixthAndSeventhExplorer.Participants
                .Single(participant => participant.ExplorerId == WellKnownUsers.SixthExplorer).ExperienceGained!.Value);
    }

    public static ExplorerExperience[] All => [SecondExplorerWithSavedTotal, SixthExplorerWithSavedTotal];
}
