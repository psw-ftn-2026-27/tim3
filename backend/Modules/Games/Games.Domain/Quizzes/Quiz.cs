using Games.Domain.Locations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Quizzes;

public sealed class Quiz : AggregateRoot
{
    public const int MinQuestionsToPublish = 3;

    private readonly List<Question> _questions = [];

    public Guid AuthorId { get; private set; }
    public QuizDetails Details { get; private set; }
    public QuizStatus Status { get; private set; }
    public Location? Location { get; private set; }
    public Guid? ThematicChallengeId { get; private set; }
    public IReadOnlyList<Question> Questions => _questions;

    private Quiz()
    {
        Details = null!;
    }

    public Quiz(Guid authorId, QuizDetails details, Guid? thematicChallengeId = null)
        : base(Guid.NewGuid())
    {
        AuthorId = authorId;
        Details = details;
        Status = QuizStatus.Draft;
        ThematicChallengeId = thematicChallengeId;
    }

    public void UpdateDetails(QuizDetails details, Location? location)
    {
        EnsureDraft();

        Details = details;
        Location = location;
    }

    public void AddQuestion(string text, List<Answer> answers)
    {
        EnsureDraft();
        _questions.Add(new Question(text, answers));
    }

    public void UpdateQuestion(Guid questionId, string text, List<Answer> answers)
    {
        EnsureDraft();
        GetQuestion(questionId).Update(text, answers);
    }

    public void RemoveQuestion(Guid questionId)
    {
        EnsureDraft();
        _questions.Remove(GetQuestion(questionId));
    }

    public void Publish()
    {
        EnsurePublishable("A quiz");

        TransitionTo(QuizStatus.Published,
            "Only a draft or retired quiz can be published.",
            QuizStatus.Draft, QuizStatus.Retired);
    }

    // P4 of thematic challenge publication: a quiz in the chain is published with its thematic challenge,
    // under the same conditions as Publish. Only ThematicChallengePublishing calls it, so the messages name the quiz.
    public void PublishWithThematicChallenge()
    {
        var subject = $"The quiz \"{Details.Title}\" in the chain";
        EnsurePublishable(subject);

        ChangeStatus(QuizStatus.Published,
            $"{subject} can be published only as a draft or retired quiz.",
            QuizStatus.Draft, QuizStatus.Retired);
    }

    public void Retire() => TransitionTo(QuizStatus.Retired,
        "Only a published quiz can be retired.",
        QuizStatus.Published);

    public void Archive() => TransitionTo(QuizStatus.Archived,
        "Only a retired quiz can be archived.",
        QuizStatus.Retired);

    public void EnsureCanBeDeleted()
    {
        if (Status != QuizStatus.Draft && Status != QuizStatus.Archived)
        {
            throw new DomainException("Only a draft or archived quiz can be deleted.");
        }
    }

    private void EnsurePublishable(string subject)
    {
        if (_questions.Count < MinQuestionsToPublish)
        {
            throw new DomainException($"{subject} requires at least {MinQuestionsToPublish} questions to be published.");
        }
        if (string.IsNullOrWhiteSpace(Details.Description))
        {
            throw new DomainException($"{subject} requires instructions to be published.");
        }
        if (Location is null)
        {
            throw new DomainException($"{subject} requires a location to be published.");
        }
    }

    private void TransitionTo(QuizStatus target, string errorMessage, params QuizStatus[] allowedFrom)
    {
        // A quiz in a thematic challenge's chain follows that thematic challenge and has no lifecycle of its own.
        if (ThematicChallengeId is not null)
        {
            throw new DomainException("A quiz in a thematic challenge changes its status only together with the thematic challenge.");
        }

        ChangeStatus(target, errorMessage, allowedFrom);
    }

    private void ChangeStatus(QuizStatus target, string errorMessage, params QuizStatus[] allowedFrom)
    {
        if (!allowedFrom.Contains(Status))
        {
            throw new DomainException(errorMessage);
        }

        Status = target;
    }

    private Question GetQuestion(Guid questionId)
    {
        var question = _questions.FirstOrDefault(question => question.Id == questionId);
        if (question is null)
        {
            throw new NotFoundException($"Question {questionId} does not exist.");
        }
        return question;
    }

    private void EnsureDraft()
    {
        if (Status != QuizStatus.Draft)
        {
            throw new DomainException("A quiz can be changed only while it is a draft.");
        }
    }
}
