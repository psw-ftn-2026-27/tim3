namespace Social.Domain.Profiles;

public static class FollowSuggestionRule
{
    // P3: a candidate can be suggested only if the user can send them a follow request now and the
    // candidate has not removed the user from their followers. The removal is remembered in the
    // profile of the one who removed, so the rule needs both profiles.
    public static bool CanSuggest(Profile user, Profile candidate, DateTime now)
    {
        return user.RelationTo(candidate.UserId, now).Kind == RelationKind.CanFollow
            && !candidate.RemovedFollowers.Contains(user.UserId);
    }
}
