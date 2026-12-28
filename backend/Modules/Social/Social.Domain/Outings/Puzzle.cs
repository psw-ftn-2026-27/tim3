using System.Globalization;
using System.Text;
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

    // P5 of the parcel calendar: an answer is correct when it matches an accepted answer regardless of
    // letter case, diacritics and spaces; "đ" counts as "dj".
    public bool Accepts(string? answer)
    {
        if (string.IsNullOrWhiteSpace(answer))
        {
            return false;
        }

        var normalizedAnswer = Normalize(answer);
        return AcceptedAnswers.Any(acceptedAnswer => Normalize(acceptedAnswer) == normalizedAnswer);
    }

    // "đ" has no decomposed form, so it is replaced first; the other letters with diacritics ("č", "ć",
    // "š", "ž") decompose into a base letter and a mark, and the marks are dropped.
    private static string Normalize(string text)
    {
        var decomposed = text.ToLowerInvariant().Replace("đ", "dj").Normalize(NormalizationForm.FormD);
        var normalized = new StringBuilder();
        foreach (var character in decomposed)
        {
            if (!char.IsWhiteSpace(character)
                && CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                normalized.Append(character);
            }
        }
        return normalized.ToString();
    }
}
