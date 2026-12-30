namespace Recommendations.Contracts;

public enum UserConnectionLookupStatus
{
    // People the user follows follow the other person.
    SharedFollows,

    // The follows lead to the other person through 2 or 3 people.
    Distant,
    None,
    Unavailable
}
