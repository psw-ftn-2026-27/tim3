namespace Games.Tests.Integration.Seeds;

internal static class GamesSeed
{
    public static object[] All => [.. QuizSeed.All, .. SocialChallengeSeed.All, .. LocationChallengeSeed.All, .. LocationChallengeParticipationSeed.All, .. QuizParticipationSeed.All, .. SocialChallengeExecutionSeed.All, .. ThematicChallengeSeed.All, .. ExplorerExperienceSeed.All, .. ThematicChallengeParticipationSeed.All, .. PersonalGoalSeed.All, .. CompetitionSeed.All, .. LobbySeed.All, .. RaceSeed.All, .. ExplorerClubSelectionSeed.All];
}
