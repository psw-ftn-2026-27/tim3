using Games.Domain.Chains;
using Games.Domain.ExplorerExperiences;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.ThematicChallengeParticipations;
using Shared.Domain.Exceptions;

namespace Games.Domain.QuizParticipations;

// Playing a quiz needs both the quiz (status, location, questions, XP) and the explorer's
// participation, so the rules that span the two live here.
public sealed class QuizPlay
{
    public const double MaxActivationDistanceInMetres = 20;

    private readonly ThematicChallengePlay _thematicChallengePlay;

    public QuizPlay(ThematicChallengePlay thematicChallengePlay)
    {
        _thematicChallengePlay = thematicChallengePlay;
    }

    // The thematic challenge and the explorer's participation in it are null for a quiz outside a chain.
    public void Activate(Quiz quiz, QuizParticipation participation, ThematicChallengeChain? chain, Position position,
        DateTime now)
    {
        EnsureSameQuiz(quiz, participation);
        // A quiz from a competition is published with it, so it is refused here until a competition can be played.
        if (quiz.ChainMembership?.Kind == ChainKind.Competition)
        {
            throw new DomainException("A quiz from a competition can be solved only in that competition.");
        }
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

    public void Answer(Quiz quiz, QuizParticipation participation, ExplorerExperience explorerExperience,
        ThematicChallengeChain? chain, Guid questionId, int answerIndex, DateTime now)
    {
        EnsureSameQuiz(quiz, participation);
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
        // The same XP is added to the explorer's total experience.
        if (participation.SolvedAt is null && participation.NextQuestionId() is null)
        {
            var experienceGained = quiz.Details.ExperiencePoints * participation.CorrectAnswerCount() / quiz.Questions.Count;
            participation.Solve(now, experienceGained);
            explorerExperience.AddExperience(experienceGained);
            _thematicChallengePlay.RecordSolved(quiz.ChainMembership?.ThematicChallengeId, quiz.Id, explorerExperience, chain, now);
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
