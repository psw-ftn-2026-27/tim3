namespace Social.Application.Clubs;

// The avatar is the address of the user's profile picture, null without a profile or a picture.
public sealed record ClubUserDto(Guid UserId, string DisplayName, string? AvatarUrl);
