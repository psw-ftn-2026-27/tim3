namespace Social.Application.ClubMembership;

// The avatar is the address of the member's profile picture, null without a profile or a picture.
public sealed record ClubMemberDto(Guid UserId, string DisplayName, MemberRole Role, string? AvatarUrl);
