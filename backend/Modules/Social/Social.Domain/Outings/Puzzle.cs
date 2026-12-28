using Shared.Domain.Exceptions;

namespace Social.Domain.Outings;

// The brain teaser in one parcel: its kind, the text members read, and the answers accepted as correct.
public sealed record Puzzle
{
    public PuzzleKind Kind { get; private init; }
    public string Text { get; private init; }
    public List<string> AcceptedAnswers { get; private init; }

    private Puzzle()
    {
        Text = null!;
        AcceptedAnswers = null!;
    }

    // P5: a puzzle has a kind, a text that is not empty and at least one accepted answer.
    // An enum accepts any number, so values outside it are rejected; an empty answer is not an answer.
    public Puzzle(PuzzleKind kind, string text, List<string>? acceptedAnswers)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new DomainException("A puzzle is a question, a message in a foreign language, scrambled letters or a riddle.");
        }
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new DomainException("A puzzle requires a text.");
        }
        if (acceptedAnswers is null || acceptedAnswers.Count < 1)
        {
            throw new DomainException("A puzzle requires at least one accepted answer.");
        }
        if (acceptedAnswers.Any(string.IsNullOrWhiteSpace))
        {
            throw new DomainException("An accepted answer cannot be empty.");
        }

        Kind = kind;
        Text = text;
        AcceptedAnswers = acceptedAnswers;
    }
}
