namespace Social.Application.OutingCalendar;

// ShowsInvitation and CanSolve are false for the organizer. P9: Destination is null before the departure day.
public sealed record OutingCalendarDto(
    Guid OutingId,
    bool ShowsInvitation,
    bool CanSolve,
    string? Destination,
    List<CalendarParcelDto> Parcels);
