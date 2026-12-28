namespace Social.Application.ProfileViewing;

// Another user's profile as the current viewer may see it: the basic identity (name, avatar),
// the personal segments, and the earned segments (completed tours, achievements) visible to the
// viewer. A null segment is one the viewer may not see or that the user has not filled in; a
// visible earned segment with no data is present but empty (P4).
public sealed record ViewedProfileDto(
    Guid UserId,
    string DisplayName,
    string? AvatarUrl,
    string? Bio,
    string? ReadinessStatus,
    int FollowerCount,
    int FollowingCount,
    IReadOnlyList<CompletedTourDto>? CompletedTours,
    AchievementsDto? Achievements);
