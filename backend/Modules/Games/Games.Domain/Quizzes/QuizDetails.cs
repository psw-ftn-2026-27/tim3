using Shared.Domain.Exceptions;

namespace Games.Domain.Quizzes;

// The details a quiz is created and updated with: a title, the instructions and the experience points it awards.
public sealed record QuizDetails
{
    public const int MinExperiencePoints = 1;
    public const int MaxExperiencePoints = 5000;

    public string Title { get; private init; }
    public string Description { get; private init; }
    public int ExperiencePoints { get; private init; }

    private QuizDetails()
    {
        Title = null!;
        Description = null!;
    }

    public QuizDetails(string title, string description, int experiencePoints)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("A quiz requires a title.");
        }
        if (experiencePoints < MinExperiencePoints || experiencePoints > MaxExperiencePoints)
        {
            throw new DomainException($"A quiz must award between {MinExperiencePoints} and {MaxExperiencePoints} experience points.");
        }

        Title = title;
        Description = description;
        ExperiencePoints = experiencePoints;
    }
}
