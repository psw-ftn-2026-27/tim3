namespace Social.Application.ProfileViewing;

// Another user's profile as the current viewer may see it: the basic identity (name, avatar)
// plus the personal segments visible to the viewer. A null segment is one the viewer may not
// see or that the user has not filled in.
public sealed record ViewedProfileDto(
    Guid UserId,
    string DisplayName,
    string? AvatarUrl,
    string? Bio,
    string? ReadinessStatus);
