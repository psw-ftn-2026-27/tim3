namespace Social.Application.OutingCalendar;

// The command returns only whether the answer was correct; the page reloads the calendar afterwards.
public sealed record AnswerOutcomeDto(bool IsCorrect);
