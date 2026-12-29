namespace Social.Application.OutingClosing;

// The members marked as present and the short description of the outing.
public sealed record RecordAttendanceDto(List<Guid> ParticipantIds, string Description);
