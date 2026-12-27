using Shared.Domain.Exceptions;

namespace Social.Domain.Profiles;

// A short readiness line ("ready for a weekend hike"), with the level that decides who may see it.
public sealed record ReadinessStatus
{
    public const int MaxLength = 80;

    public string Text { get; private init; }
    public ProfileVisibility Visibility { get; private init; }

    private ReadinessStatus()
    {
        Text = null!;
    }

    public ReadinessStatus(string text, ProfileVisibility visibility)
    {
        // P4: the text may be empty; a missing text counts as empty.
        text ??= string.Empty;
        // P3: the text is at most 80 characters long.
        if (text.Length > MaxLength)
        {
            throw new DomainException($"A readiness status can have at most {MaxLength} characters.");
        }

        Text = text;
        Visibility = visibility;
    }
}
