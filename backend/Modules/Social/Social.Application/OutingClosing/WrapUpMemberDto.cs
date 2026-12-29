namespace Social.Application.OutingClosing;

// A current member of the club; HasParticipated marks a member who attempted at least one puzzle.
public sealed record WrapUpMemberDto(Guid UserId, string DisplayName, bool HasParticipated);
