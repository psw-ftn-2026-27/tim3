using Games.Domain.Races;

namespace Games.Tests.Integration.Seeds;

internal static class RaceSeed
{
    public static readonly Race ApatinRaceInPlay;
    // Closed by its timer. The race of the second game through Bečej is not stored, because nobody has acted in it.
    public static readonly Race FinishedBecejRace;
    public static readonly Race KulaRaceWithOnlyFoxesCompeting;

    static RaceSeed()
    {
        var apatinStartedAt = LobbySeed.ApatinLobbyInPlay.GameStartsAt!.Value;
        ApatinRaceInPlay = new(LobbySeed.ApatinLobbyInPlay, [QuizSeed.PublishedApatinRaceChainQuiz.Id, LocationChallengeSeed.ApatinRaceChainHiddenBoats.Id], apatinStartedAt);
        ApatinRaceInPlay.RecordSolved(RacingExplorers.AlmostFinished, QuizSeed.PublishedApatinRaceChainQuiz.Id, apatinStartedAt.AddMinutes(1));

        var becejStartedAt = LobbySeed.FinishedBecejLobby.GameStartsAt!.Value;
        FinishedBecejRace = new(LobbySeed.FinishedBecejLobby, [LocationChallengeSeed.BecejRaceChainHiddenLocks.Id], becejStartedAt);
        FinishedBecejRace.RecordSolved(RacingExplorers.YesterdaysWinner, LocationChallengeSeed.BecejRaceChainHiddenLocks.Id, becejStartedAt.AddMinutes(10));
        FinishedBecejRace.Award(RacingExplorers.YesterdaysWinner, CompetitionSeed.ActiveBecejRace.Details.ExperienceGained);

        var kulaStartedAt = LobbySeed.KulaLobbyInPlay.GameStartsAt!.Value;
        KulaRaceWithOnlyFoxesCompeting = new(LobbySeed.KulaLobbyInPlay, [SocialChallengeSeed.PublishedKulaRaceChainGathering.Id], kulaStartedAt);
        KulaRaceWithOnlyFoxesCompeting.Abandon(RacingExplorers.FirstOwl, kulaStartedAt.AddMinutes(1));
        KulaRaceWithOnlyFoxesCompeting.Abandon(RacingExplorers.SecondOwl, kulaStartedAt.AddMinutes(1));
    }

    public static Race[] All => [ApatinRaceInPlay, FinishedBecejRace, KulaRaceWithOnlyFoxesCompeting];
}
