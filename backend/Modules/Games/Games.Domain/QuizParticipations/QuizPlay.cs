using Games.Domain.ExplorerExperiences;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.Races;
using Games.Domain.ThematicChallengeParticipations;
using Shared.Domain.Exceptions;

namespace Games.Domain.QuizParticipations;

// Playing a quiz needs both the quiz (status, location, questions, XP) and the explorer's
// participation, so the rules that span the two live here.
public sealed class QuizPlay
{
    public const double MaxActivationDistanceInMetres = 20;

    private readonly ThematicChallengePlay _thematicChallengePlay;
    private readonly CompetitionRace _competitionRace;

    public QuizPlay(ThematicChallengePlay thematicChallengePlay, CompetitionRace competitionRace)
    {
        _thematicChallengePlay = thematicChallengePlay;
        _competitionRace = competitionRace;
    }

    // The thematic challenge and the explorer's participation in it are null for a quiz outside a chain.
    // The race is the one the quiz is played in, or, for a participation outside a race, the one the explorer is in now.
    public void Activate(Quiz quiz, QuizParticipation participation, ThematicChallengeChain? chain, Race? race,
        Position position, DateTime now)
    {
        EnsureSameQuiz(quiz, participation);
        _competitionRace.EnsureCanActivate(quiz.ChainMembership, quiz.Id, participation.LobbyId, race, participation.ExplorerId, now);
        if (quiz.Status != QuizStatus.Published || quiz.Location is null)
        {
            throw new DomainException("This quiz is not available.");
        }
        position.EnsureFresh(now);
        if (position.Location.DistanceTo(quiz.Location) > MaxActivationDistanceInMetres)
        {
            throw new DomainException("You're too far away.");
        }
        _thematicChallengePlay.ActivateChainChallenge(quiz.ChainMembership?.ThematicChallengeId, quiz.Id, chain, now);

        participation.StartPass(quiz.Questions.Select(question => question.Id).ToList());
    }

    // The run is null for a quiz solved outside a race.
    public void Answer(Quiz quiz, QuizParticipation participation, ExplorerExperience explorerExperience,
        ThematicChallengeChain? chain, CompetitionRun? run, Guid questionId, int answerIndex, DateTime now)
    {
        EnsureSameQuiz(quiz, participation);
        _competitionRace.EnsureCanSolve(quiz.ChainMembership, quiz.Id, run, participation.ExplorerId, now);
        _thematicChallengePlay.EnsureNotExpired(quiz.ChainMembership?.ThematicChallengeId, chain, now);
        var question = quiz.Questions.FirstOrDefault(question => question.Id == questionId)
            ?? throw new NotFoundException($"Question {questionId} does not exist.");
        if (answerIndex < 0 || answerIndex >= question.Answers.Count)
        {
            throw new DomainException("The chosen answer does not exist.");
        }

        participation.Record(questionId, answerIndex, question.Answers[answerIndex].IsCorrect, now);

        // P4, P5: the end of the first pass solves the quiz with its XP times the share of correct
        // answers, rounded down. A later pass finds the quiz already solved, so it awards nothing (P6).
        // The same XP is added to the explorer's total experience. A quiz from a competition has no XP of its own.
        if (participation.CanBeSolved())
        {
            var experienceGained = quiz.Details.ExperiencePoints * participation.CorrectAnswerCount() / quiz.Questions.Count;
            participation.Solve(now, experienceGained);
            explorerExperience.AddExperience(experienceGained);
            _thematicChallengePlay.RecordSolved(quiz.ChainMembership?.ThematicChallengeId, quiz.Id, explorerExperience, chain, now);
            _competitionRace.RecordSolved(quiz.Id, run, participation.ExplorerId, now);
        }
    }

    private static void EnsureSameQuiz(Quiz quiz, QuizParticipation participation)
    {
        if (participation.QuizId != quiz.Id)
        {
            throw new DomainException("The participation belongs to another quiz.");
        }
    }
}
