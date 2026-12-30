namespace Social.Application.ProfileViewing;

// How the viewer is connected to another user through the people they follow. None means there is
// nothing to show, for whatever reason. With SharedFollows, SharedFollowCount is null when the number
// must not be shown.
public sealed record ConnectionDto(ConnectionKind Kind, int? SharedFollowCount);
