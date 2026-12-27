using Shared.Domain.Exceptions;

namespace Social.Domain.Profiles;

// A short self-description, with the level that decides who may see it.
public sealed record Bio
{
    public const int MaxLength = 280;

    public string Text { get; private init; }
    public ProfileVisibility Visibility { get; private init; }

    private Bio()
    {
        Text = null!;
    }

    public Bio(string text, ProfileVisibility visibility)
    {
        // P4: the text may be empty; a missing text counts as empty.
        text ??= string.Empty;
        // P2: the text is at most 280 characters long.
        if (text.Length > MaxLength)
        {
            throw new DomainException($"A bio can have at most {MaxLength} characters.");
        }

        Text = text;
        Visibility = visibility;
    }
}
