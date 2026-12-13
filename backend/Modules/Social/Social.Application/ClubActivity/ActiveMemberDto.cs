namespace Social.Application.ClubActivity;

public sealed record ActiveMemberDto(Guid UserId, string DisplayName, int Participations);
