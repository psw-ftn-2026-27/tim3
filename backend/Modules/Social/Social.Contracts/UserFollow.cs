namespace Social.Contracts;

// One user follows another. Identifiers only.
public sealed record UserFollow(Guid FollowerId, Guid FollowedId);
