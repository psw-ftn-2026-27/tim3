namespace Recommendations.Contracts;

// A person the user could know, and why. SharedFollowCount is null when the number must not be
// shown, because it would reveal whom someone follows; HasSharedFollows still tells the reason exists.
public sealed record UserCandidate(
    Guid UserId,
    bool HasSharedFollows,
    int? SharedFollowCount,
    List<Guid> SharedClubIds);
