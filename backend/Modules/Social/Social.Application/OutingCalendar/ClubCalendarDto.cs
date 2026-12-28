namespace Social.Application.OutingCalendar;

// Calendar is null when the club has no scheduled outing or the user is not a member of the club.
public sealed record ClubCalendarDto(OutingCalendarDto? Calendar);
