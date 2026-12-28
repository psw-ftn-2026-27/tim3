using Social.Domain.Outings;

namespace Social.Application.OutingCalendar;

// P3, P8: a locked parcel has no kind and no text, and no parcel carries the accepted answers.
public sealed record CalendarParcelDto(
    DateOnly Day,
    ParcelState State,
    bool IsOpened,
    bool IsSolved,
    PuzzleKind? Kind,
    string? Text);
