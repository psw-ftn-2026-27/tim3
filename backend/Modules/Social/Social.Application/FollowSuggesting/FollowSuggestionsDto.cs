namespace Social.Application.FollowSuggesting;

// IsAvailable is false when suggestions cannot be made right now. That differs from an empty list,
// which means there is nobody to suggest.
public sealed record FollowSuggestionsDto(bool IsAvailable, List<FollowSuggestionDto> Suggestions);
