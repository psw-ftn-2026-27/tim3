using Social.Domain.Profiles;

namespace Social.Application.ProfileEditing;

public sealed record MyIdentityDto(
    string? AvatarUrl,
    string Bio,
    ProfileVisibility BioVisibility,
    string ReadinessStatus,
    ProfileVisibility ReadinessStatusVisibility,
    ProfileVisibility CompletedToursVisibility,
    ProfileVisibility AchievementsVisibility);
