using Games.Domain.ExplorerExperiences;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.QuizParticipations;

// Playing a quiz needs both the quiz (status, location, questions, XP) and the explorer's
// participation, so the rules that span the two live here.
public sealed class QuizPlay
{
    public const double MaxActivationDistanceInMetres = 20;

    private readonly ThematicChallengePlay _thematicChallengePlay = new();

    // The thematic challenge and the explorer's participation in it are null for a quiz outside a chain.
    public void Activate(Quiz quiz, QuizParticipation participation, ThematicChallenge? thematicChallenge,
        ThematicChallengeParticipation? thematicParticipation, Position position, DateTime now)
    {
        EnsureSameQuiz(quiz, participation);
        if (quiz.Status != QuizStatus.Published || quiz.Location is null)
        {
            throw new DomainException("This quiz is not available.");
        }
        position.EnsureFresh(now);
        if (position.Location.DistanceTo(quiz.Location) > MaxActivationDistanceInMetres)
        {
            throw new DomainException("You're too far away.");
        }
        ActivateInThematicChallenge(quiz, thematicChallenge, thematicParticipation, now);

        participation.StartPass(quiz.Questions.Select(question => question.Id).ToList());
    }

    public void Answer(Quiz quiz, QuizParticipation participation, ExplorerExperience explorerExperience,
        ThematicChallenge? thematicChallenge, ThematicChallengeParticipation? thematicParticipation,
        IReadOnlyCollection<Guid> chainChallengeIds, Guid questionId, int answerIndex, DateTime now)
    {
        EnsureSameQuiz(quiz, participation);
        EnsureThematicChallengeNotExpired(quiz, thematicChallenge, now);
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
            RecordSolvedInThematicChallenge(quiz, explorerExperience, thematicChallenge, thematicParticipation,
                chainChallengeIds, now);
        }
    }

    // P2, P6, P7: a quiz from a chain becomes the active challenge in the explorer's participation only once it
    // is really started, so this runs after the quiz's own rules.
    private void ActivateInThematicChallenge(Quiz quiz, ThematicChallenge? thematicChallenge,
        ThematicChallengeParticipation? thematicParticipation, DateTime now)
    {
        if (quiz.ThematicChallengeId is null)
        {
            return;
        }
        if (thematicChallenge is null || thematicChallenge.Id != quiz.ThematicChallengeId || thematicParticipation is null)
        {
            throw new DomainException("This quiz is not in an available thematic challenge.");
        }

        _thematicChallengePlay.Activate(thematicChallenge, thematicParticipation, quiz.Id, now);
    }

    // P6: from the moment its thematic challenge expires, a quiz from a chain cannot be solved any more.
    private static void EnsureThematicChallengeNotExpired(Quiz quiz, ThematicChallenge? thematicChallenge, DateTime now)
    {
        if (quiz.ThematicChallengeId is null)
        {
            return;
        }
        if (thematicChallenge is null || thematicChallenge.Id != quiz.ThematicChallengeId || thematicChallenge.IsExpiredAt(now))
        {
            throw new DomainException("The thematic challenge of this quiz has expired.");
        }
    }

    // P4, P5: a solved quiz from a chain is solved in the explorer's participation as well,
    // and the bonus for a completed chain is added to the explorer's total experience.
    private static void RecordSolvedInThematicChallenge(Quiz quiz, ExplorerExperience explorerExperience,
        ThematicChallenge? thematicChallenge, ThematicChallengeParticipation? thematicParticipation,
        IReadOnlyCollection<Guid> chainChallengeIds, DateTime now)
    {
        if (quiz.ThematicChallengeId is null)
        {
            return;
        }
        if (thematicChallenge is null || thematicChallenge.Id != quiz.ThematicChallengeId
            || thematicParticipation is null || thematicParticipation.ThematicChallengeId != quiz.ThematicChallengeId)
        {
            throw new DomainException("This quiz is not active in its thematic challenge.");
        }

        thematicParticipation.RecordSolved(quiz.Id, chainChallengeIds, thematicChallenge.ExperienceGained, now);
        if (thematicParticipation.Status == ThematicChallengeParticipationStatus.Solved)
        {
            explorerExperience.AddExperience(thematicParticipation.ExperienceGained ?? 0);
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
