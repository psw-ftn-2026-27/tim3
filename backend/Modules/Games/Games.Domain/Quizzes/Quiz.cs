using Games.Domain.Chains;
using Games.Domain.Locations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Quizzes;

public sealed class Quiz : AggregateRoot
{
    public const int MinQuestionsToPublish = 3;

    private readonly List<Question> _questions = [];
    // Grows with every change of the details, the location, the status or the conquest mark, so of two such
    // changes made at the same time the later one is refused.
    private long _revision;

    public Guid AuthorId { get; private set; }
    public QuizDetails Details { get; private set; }
    public QuizStatus Status { get; private set; }
    public Location? Location { get; private set; }
    public ChainMembership? ChainMembership { get; private set; }
    public bool IsForConquest { get; private set; }
    public IReadOnlyList<Question> Questions => _questions;

    private Quiz()
    {
        Details = null!;
    }

    public Quiz(Guid authorId, QuizDetails details, ChainMembership? chainMembership = null)
        : base(Guid.NewGuid())
    {
        EnsureValidExperience(details, chainMembership);

        AuthorId = authorId;
        Details = details;
        Status = QuizStatus.Draft;
        ChainMembership = chainMembership;
    }

    public void UpdateDetails(QuizDetails details, Location? location)
    {
        EnsureDraft();
        EnsureValidExperience(details, ChainMembership);
        if (IsForConquest && location is null)
        {
            throw new DomainException("The location of a quiz used for conquest cannot be removed.");
        }

        Details = details;
        Location = location;
        _revision++;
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

    // P4 of thematic challenge publication and of the competition lifecycle: a quiz in a chain is published with its
    // thematic challenge or competition, under the same conditions as Publish. Only ThematicChallengePublishing and
    // CompetitionPublishing call it, so the messages name the quiz.
    public void PublishWithChain()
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

    public void Archive()
    {
        TransitionTo(QuizStatus.Archived,
            "Only a retired quiz can be archived.",
            QuizStatus.Retired);

        // An archived quiz is no longer solved, so it does not count in its neighbourhood.
        IsForConquest = false;
    }

    public void UseForConquest()
    {
        if (ChainMembership is not null)
        {
            throw new DomainException("A quiz in a chain cannot be used for conquest.");
        }
        if (Status == QuizStatus.Archived)
        {
            throw new DomainException("An archived quiz cannot be used for conquest.");
        }
        if (Location is null)
        {
            throw new DomainException("A quiz requires a location to be used for conquest.");
        }

        IsForConquest = true;
        _revision++;
    }

    public void RemoveFromConquest()
    {
        IsForConquest = false;
        _revision++;
    }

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
        // A quiz in a chain follows its thematic challenge or competition and has no lifecycle of its own.
        if (ChainMembership is not null)
        {
            throw new DomainException("A quiz in a chain changes its status only together with its thematic challenge or competition.");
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
        _revision++;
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

    // Only the placement in a competition brings experience, so a quiz in its chain awards none of its own.
    private static void EnsureValidExperience(QuizDetails details, ChainMembership? chainMembership)
    {
        var inCompetition = chainMembership?.Kind == ChainKind.Competition;
        if (inCompetition && details.ExperiencePoints != 0)
        {
            throw new DomainException("A quiz in a competition does not award experience points of its own.");
        }
        if (!inCompetition && details.ExperiencePoints == 0)
        {
            throw new DomainException("A quiz must award at least 1 experience point.");
        }
    }

    private void EnsureDraft()
    {
        if (Status != QuizStatus.Draft)
        {
            throw new DomainException("A quiz can be changed only while it is a draft.");
        }
    }
}
