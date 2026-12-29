using Social.Domain.Outings;

namespace Social.Application.Outings;

// P8: the accepted answers are not read, so they cannot reach the client.
public sealed record PuzzleContentRowDto(DateOnly Day, PuzzleKind Kind, string Text);
