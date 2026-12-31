using Games.Domain.QuizParticipations;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class QuizParticipationSeed
{
    private static readonly DateTime AnsweredAt = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    public static readonly QuizParticipation SynagogueBeforeLastAnswerOfFirstPass;
    public static readonly QuizParticipation SolvedDanubeParkWithTwoCorrect;
    public static readonly QuizParticipation SynagogueSolvedBySecondExplorer;
    public static readonly QuizParticipation DanubeParkBeforeLastAnswerBySecondExplorer;
    public static readonly QuizParticipation EighthExplorerSolvedTheDanubeQuiz;
    public static readonly QuizParticipation ApatinRaceQuizSolvedByTheAlmostFinished;
    public static readonly QuizParticipation ApatinRaceQuizBeforeLastAnswer;

    static QuizParticipationSeed()
    {
        SynagogueBeforeLastAnswerOfFirstPass = new(QuizSeed.PublishedSynagogueQuiz.Id, WellKnownUsers.Explorer);
        SynagogueBeforeLastAnswerOfFirstPass.StartPass(QuizSeed.PublishedSynagogueQuiz.Questions.Select(question => question.Id).ToList());
        SynagogueBeforeLastAnswerOfFirstPass.Record(QuizSeed.PublishedSynagogueQuiz.Questions[0].Id, 0, true, AnsweredAt);
        SynagogueBeforeLastAnswerOfFirstPass.Record(QuizSeed.PublishedSynagogueQuiz.Questions[1].Id, 1, false, AnsweredAt);

        SolvedDanubeParkWithTwoCorrect = new(QuizSeed.PublishedDanubeParkQuiz.Id, WellKnownUsers.Explorer);
        SolvedDanubeParkWithTwoCorrect.StartPass(QuizSeed.PublishedDanubeParkQuiz.Questions.Select(question => question.Id).ToList());
        SolvedDanubeParkWithTwoCorrect.Record(QuizSeed.PublishedDanubeParkQuiz.Questions[0].Id, 0, true, AnsweredAt);
        SolvedDanubeParkWithTwoCorrect.Record(QuizSeed.PublishedDanubeParkQuiz.Questions[1].Id, 0, true, AnsweredAt);
        SolvedDanubeParkWithTwoCorrect.Record(QuizSeed.PublishedDanubeParkQuiz.Questions[2].Id, 1, false, AnsweredAt);
        SolvedDanubeParkWithTwoCorrect.Solve(AnsweredAt, 40);

        SynagogueSolvedBySecondExplorer = new(QuizSeed.PublishedSynagogueQuiz.Id, WellKnownUsers.SecondExplorer);
        SynagogueSolvedBySecondExplorer.StartPass(QuizSeed.PublishedSynagogueQuiz.Questions.Select(question => question.Id).ToList());
        SynagogueSolvedBySecondExplorer.Record(QuizSeed.PublishedSynagogueQuiz.Questions[0].Id, 0, true, AnsweredAt);
        SynagogueSolvedBySecondExplorer.Record(QuizSeed.PublishedSynagogueQuiz.Questions[1].Id, 0, true, AnsweredAt);
        SynagogueSolvedBySecondExplorer.Record(QuizSeed.PublishedSynagogueQuiz.Questions[2].Id, 0, true, AnsweredAt);
        SynagogueSolvedBySecondExplorer.Solve(AnsweredAt, 40);

        DanubeParkBeforeLastAnswerBySecondExplorer = new(QuizSeed.PublishedDanubeParkQuiz.Id, WellKnownUsers.SecondExplorer);
        DanubeParkBeforeLastAnswerBySecondExplorer.StartPass(QuizSeed.PublishedDanubeParkQuiz.Questions.Select(question => question.Id).ToList());
        DanubeParkBeforeLastAnswerBySecondExplorer.Record(QuizSeed.PublishedDanubeParkQuiz.Questions[0].Id, 0, true, AnsweredAt);
        DanubeParkBeforeLastAnswerBySecondExplorer.Record(QuizSeed.PublishedDanubeParkQuiz.Questions[1].Id, 1, false, AnsweredAt);

        var danubeQuiz = QuizSeed.PublishedHungaryMonthChainDanubeQuiz;
        EighthExplorerSolvedTheDanubeQuiz = new(danubeQuiz.Id, WellKnownUsers.EighthExplorer);
        EighthExplorerSolvedTheDanubeQuiz.StartPass(danubeQuiz.Questions.Select(question => question.Id).ToList());
        EighthExplorerSolvedTheDanubeQuiz.Record(danubeQuiz.Questions[0].Id, 0, true, AnsweredAt);
        EighthExplorerSolvedTheDanubeQuiz.Record(danubeQuiz.Questions[1].Id, 0, true, AnsweredAt);
        EighthExplorerSolvedTheDanubeQuiz.Record(danubeQuiz.Questions[2].Id, 0, true, AnsweredAt);
        EighthExplorerSolvedTheDanubeQuiz.Solve(AnsweredAt, danubeQuiz.Details.ExperiencePoints);

        var apatinQuiz = QuizSeed.PublishedApatinRaceChainQuiz;
        var apatinLobby = LobbySeed.ApatinLobbyInPlay;
        var answeredInRaceAt = apatinLobby.GameStartsAt!.Value.AddMinutes(1);
        ApatinRaceQuizSolvedByTheAlmostFinished = new(apatinQuiz.Id, RacingExplorers.AlmostFinished, apatinLobby.Id);
        ApatinRaceQuizSolvedByTheAlmostFinished.StartPass(apatinQuiz.Questions.Select(question => question.Id).ToList());
        ApatinRaceQuizSolvedByTheAlmostFinished.Record(apatinQuiz.Questions[0].Id, 0, true, answeredInRaceAt);
        ApatinRaceQuizSolvedByTheAlmostFinished.Record(apatinQuiz.Questions[1].Id, 0, true, answeredInRaceAt);
        ApatinRaceQuizSolvedByTheAlmostFinished.Record(apatinQuiz.Questions[2].Id, 0, true, answeredInRaceAt);
        ApatinRaceQuizSolvedByTheAlmostFinished.Solve(answeredInRaceAt, 0);

        ApatinRaceQuizBeforeLastAnswer = new(apatinQuiz.Id, RacingExplorers.BeforeLastQuizAnswer, apatinLobby.Id);
        ApatinRaceQuizBeforeLastAnswer.StartPass(apatinQuiz.Questions.Select(question => question.Id).ToList());
        ApatinRaceQuizBeforeLastAnswer.Record(apatinQuiz.Questions[0].Id, 0, true, answeredInRaceAt);
        ApatinRaceQuizBeforeLastAnswer.Record(apatinQuiz.Questions[1].Id, 0, true, answeredInRaceAt);
    }

    public static QuizParticipation[] All => [SynagogueBeforeLastAnswerOfFirstPass, SolvedDanubeParkWithTwoCorrect, SynagogueSolvedBySecondExplorer, DanubeParkBeforeLastAnswerBySecondExplorer, EighthExplorerSolvedTheDanubeQuiz, ApatinRaceQuizSolvedByTheAlmostFinished, ApatinRaceQuizBeforeLastAnswer];
}
