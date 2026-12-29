namespace Social.Application.FollowSuggesting;

// A suggested person and why. SharedFollowCount is null when the number must not be shown;
// HasSharedFollows then still tells that someone the user follows also follows this person.
public sealed record FollowSuggestionDto(
    Guid UserId,
    string DisplayName,
    string? AvatarUrl,
    bool HasSharedFollows,
    int? SharedFollowCount,
    List<string> SharedClubNames);
