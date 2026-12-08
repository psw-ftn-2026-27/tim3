using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallenges;

// What the people who solve a social challenge receive: the experience it awards and the message they see.
public sealed record Completion
{
    private const int MaximumExperienceGained = 20000;

    public int ExperienceGained { get; private init; }
    public string EndMessage { get; private init; }

    private Completion()
    {
        EndMessage = null!;
    }

    public Completion(int experienceGained, string endMessage)
    {
        if (experienceGained < 0 || experienceGained > MaximumExperienceGained)
        {
            throw new DomainException($"A social challenge requires experience between 0 and {MaximumExperienceGained}.");
        }
        if (string.IsNullOrWhiteSpace(endMessage))
        {
            throw new DomainException("A social challenge requires an end message.");
        }

        ExperienceGained = experienceGained;
        EndMessage = endMessage;
    }
}
