using Social.Domain.Outings;

namespace Social.Application.OutingPlanning;

public sealed record ScheduleOutingParcelDto(
    DateOnly Day,
    PuzzleKind Kind,
    string Text,
    List<string> AcceptedAnswers);
