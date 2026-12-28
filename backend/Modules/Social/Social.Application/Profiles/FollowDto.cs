namespace Social.Application.Profiles;

// One following between two users, for the ISocialApi contract.
public sealed record FollowDto(Guid FollowerId, Guid FollowedId);
