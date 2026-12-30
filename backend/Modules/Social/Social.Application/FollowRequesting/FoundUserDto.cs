using Social.Application.Profiles;

namespace Social.Application.FollowRequesting;

public sealed record FoundUserDto(Guid UserId, string DisplayName, string? AvatarUrl, RelationDto Relation);
