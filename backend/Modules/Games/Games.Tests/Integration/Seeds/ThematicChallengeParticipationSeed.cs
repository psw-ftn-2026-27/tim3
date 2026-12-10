using Games.Domain.ThematicChallengeParticipations;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class ThematicChallengeParticipationSeed
{
    private static readonly DateTime SolvedAt = new(2026, 11, 22, 9, 0, 0, DateTimeKind.Utc);

    public static readonly ThematicChallengeParticipation SixthExplorerBeforeTheLastHungaryChallenge;
    public static readonly ThematicChallengeParticipation SeventhExplorerWithTheActiveHungaryGathering;
    public static readonly ThematicChallengeParticipation EighthExplorerSolvedHungaryMonth;

    static ThematicChallengeParticipationSeed()
    {
        var hungary = ThematicChallengeSeed.PublishedCurrentHungaryMonth;
        var budapestBridges = LocationChallengeSeed.HungaryMonthChainBudapestBridges;
        var lakeBalaton = LocationChallengeSeed.HungaryMonthChainLakeBalaton;
        var gathering = SocialChallengeSeed.PublishedHungaryMonthChainGatheringOnTheChainBridge;
        var danubeQuiz = QuizSeed.PublishedHungaryMonthChainDanubeQuiz;
        Guid[] hungaryChain = [budapestBridges.Id, lakeBalaton.Id, gathering.Id, danubeQuiz.Id];

        SixthExplorerBeforeTheLastHungaryChallenge = new(WellKnownUsers.SixthExplorer, hungary.Id);
        SixthExplorerBeforeTheLastHungaryChallenge.Activate(budapestBridges.Id);
        SixthExplorerBeforeTheLastHungaryChallenge.RecordSolved(budapestBridges.Id, hungaryChain, hungary.ExperienceGained, SolvedAt);
        SixthExplorerBeforeTheLastHungaryChallenge.Activate(gathering.Id);
        SixthExplorerBeforeTheLastHungaryChallenge.RecordSolved(gathering.Id, hungaryChain, hungary.ExperienceGained, SolvedAt);
        SixthExplorerBeforeTheLastHungaryChallenge.Activate(danubeQuiz.Id);
        SixthExplorerBeforeTheLastHungaryChallenge.RecordSolved(danubeQuiz.Id, hungaryChain, hungary.ExperienceGained, SolvedAt);
        SixthExplorerBeforeTheLastHungaryChallenge.Activate(lakeBalaton.Id);

        SeventhExplorerWithTheActiveHungaryGathering = new(WellKnownUsers.SeventhExplorer, hungary.Id);
        SeventhExplorerWithTheActiveHungaryGathering.Activate(gathering.Id);

        EighthExplorerSolvedHungaryMonth = new(WellKnownUsers.EighthExplorer, hungary.Id);
        EighthExplorerSolvedHungaryMonth.Activate(budapestBridges.Id);
        EighthExplorerSolvedHungaryMonth.RecordSolved(budapestBridges.Id, hungaryChain, hungary.ExperienceGained, SolvedAt);
        EighthExplorerSolvedHungaryMonth.Activate(gathering.Id);
        EighthExplorerSolvedHungaryMonth.RecordSolved(gathering.Id, hungaryChain, hungary.ExperienceGained, SolvedAt);
        EighthExplorerSolvedHungaryMonth.Activate(danubeQuiz.Id);
        EighthExplorerSolvedHungaryMonth.RecordSolved(danubeQuiz.Id, hungaryChain, hungary.ExperienceGained, SolvedAt);
        EighthExplorerSolvedHungaryMonth.Activate(lakeBalaton.Id);
        EighthExplorerSolvedHungaryMonth.RecordSolved(lakeBalaton.Id, hungaryChain, hungary.ExperienceGained, SolvedAt);
    }

    public static ThematicChallengeParticipation[] All => [SixthExplorerBeforeTheLastHungaryChallenge,
        SeventhExplorerWithTheActiveHungaryGathering, EighthExplorerSolvedHungaryMonth];
}
