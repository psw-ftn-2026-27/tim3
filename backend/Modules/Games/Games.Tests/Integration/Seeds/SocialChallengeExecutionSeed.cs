using Games.Domain.SocialChallengeExecutions;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class SocialChallengeExecutionSeed
{
    private static readonly DateTime StartedAt = new(2026, 11, 20, 11, 10, 0, DateTimeKind.Utc);

    public static readonly SocialChallengeExecution NoonOnTheSquareSolvedByExplorerAndSecondExplorer;
    public static readonly SocialChallengeExecution NoonOnTheSquareSolvedBySecondAndThirdExplorer;
    public static readonly SocialChallengeExecution HungaryChainGatheringStartedBySeventhExplorer;
    public static readonly SocialChallengeExecution HungaryChainGatheringSolvedByEighthAndNinthExplorer;
    public static readonly SocialChallengeExecution NoonOnTheSquareSolvedBySixthAndSeventhExplorer;

    // An explorer is active for 30 seconds after a report only, so this one is made anew on every reseed. Both Foxes
    // have joined it, and one more report from the circle gathers them.
    public static SocialChallengeExecution KulaRaceGatheringJoinedByBothFoxes()
    {
        var now = DateTime.UtcNow;
        var foxes = RaceSeed.KulaRaceWithOnlyFoxesCompeting.ParticipantOf(RacingExplorers.FirstFox)!;
        var execution = new SocialChallengeExecution(SocialChallengeSeed.PublishedKulaRaceChainGathering.Id, RacingExplorers.FirstFox, now, foxes.TeamId);
        execution.Join(RacingExplorers.FirstFox, now);
        execution.Join(RacingExplorers.SecondFox, now);
        return execution;
    }

    static SocialChallengeExecutionSeed()
    {
        NoonOnTheSquareSolvedByExplorerAndSecondExplorer = new(SocialChallengeSeed.PublishedNoonOnTheSquare.Id, WellKnownUsers.Explorer, StartedAt);
        NoonOnTheSquareSolvedByExplorerAndSecondExplorer.Join(WellKnownUsers.Explorer, StartedAt);
        NoonOnTheSquareSolvedByExplorerAndSecondExplorer.Join(WellKnownUsers.SecondExplorer, StartedAt);
        NoonOnTheSquareSolvedByExplorerAndSecondExplorer.Solve(StartedAt.AddSeconds(10), SocialChallengeSeed.PublishedNoonOnTheSquare.Completion.ExperienceGained, []);

        NoonOnTheSquareSolvedBySecondAndThirdExplorer = new(SocialChallengeSeed.PublishedNoonOnTheSquare.Id, WellKnownUsers.SecondExplorer, StartedAt.AddDays(1));
        NoonOnTheSquareSolvedBySecondAndThirdExplorer.Join(WellKnownUsers.SecondExplorer, StartedAt.AddDays(1));
        NoonOnTheSquareSolvedBySecondAndThirdExplorer.Join(WellKnownUsers.ThirdExplorer, StartedAt.AddDays(1));
        NoonOnTheSquareSolvedBySecondAndThirdExplorer.Solve(StartedAt.AddDays(1).AddSeconds(10), SocialChallengeSeed.PublishedNoonOnTheSquare.Completion.ExperienceGained, []);

        NoonOnTheSquareSolvedBySixthAndSeventhExplorer = new(SocialChallengeSeed.PublishedNoonOnTheSquare.Id, WellKnownUsers.SixthExplorer,
            StartedAt.AddDays(2));
        NoonOnTheSquareSolvedBySixthAndSeventhExplorer.Join(WellKnownUsers.SixthExplorer, StartedAt.AddDays(2));
        NoonOnTheSquareSolvedBySixthAndSeventhExplorer.Join(WellKnownUsers.SeventhExplorer, StartedAt.AddDays(2));
        NoonOnTheSquareSolvedBySixthAndSeventhExplorer.Solve(StartedAt.AddDays(2).AddSeconds(10), SocialChallengeSeed.PublishedNoonOnTheSquare.Completion.ExperienceGained, []);

        var hungaryGathering = SocialChallengeSeed.PublishedHungaryMonthChainGatheringOnTheChainBridge;
        HungaryChainGatheringStartedBySeventhExplorer = new(hungaryGathering.Id, WellKnownUsers.SeventhExplorer, StartedAt.AddDays(2));
        HungaryChainGatheringStartedBySeventhExplorer.Join(WellKnownUsers.SeventhExplorer, StartedAt.AddDays(2));

        HungaryChainGatheringSolvedByEighthAndNinthExplorer = new(hungaryGathering.Id, WellKnownUsers.EighthExplorer, StartedAt.AddDays(1));
        HungaryChainGatheringSolvedByEighthAndNinthExplorer.Join(WellKnownUsers.EighthExplorer, StartedAt.AddDays(1));
        HungaryChainGatheringSolvedByEighthAndNinthExplorer.Join(WellKnownUsers.NinthExplorer, StartedAt.AddDays(1));
        HungaryChainGatheringSolvedByEighthAndNinthExplorer.Solve(StartedAt.AddDays(1).AddSeconds(10), hungaryGathering.Completion.ExperienceGained, []);
    }

    public static SocialChallengeExecution[] All => [NoonOnTheSquareSolvedByExplorerAndSecondExplorer, NoonOnTheSquareSolvedBySecondAndThirdExplorer,
        NoonOnTheSquareSolvedBySixthAndSeventhExplorer, HungaryChainGatheringStartedBySeventhExplorer, HungaryChainGatheringSolvedByEighthAndNinthExplorer,
        KulaRaceGatheringJoinedByBothFoxes()];
}
