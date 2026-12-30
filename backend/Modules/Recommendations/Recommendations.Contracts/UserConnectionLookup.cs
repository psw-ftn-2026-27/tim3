namespace Recommendations.Contracts;

// The answer to "how is this user connected to that person". It never tells through whom. With shared
// follows, SharedFollowCount is null when the number must not be shown, because it would reveal whom
// someone follows. Unavailable links are an answer, not an exception.
public sealed record UserConnectionLookup(UserConnectionLookupStatus Status, int? SharedFollowCount)
{
    public static UserConnectionLookup SharedFollows(int? sharedFollowCount)
    {
        return new UserConnectionLookup(UserConnectionLookupStatus.SharedFollows, sharedFollowCount);
    }

    public static UserConnectionLookup Distant()
    {
        return new UserConnectionLookup(UserConnectionLookupStatus.Distant, null);
    }

    public static UserConnectionLookup None()
    {
        return new UserConnectionLookup(UserConnectionLookupStatus.None, null);
    }

    public static UserConnectionLookup Unavailable()
    {
        return new UserConnectionLookup(UserConnectionLookupStatus.Unavailable, null);
    }
}
