namespace Recommendations.Core.UserGraph;

// Whether follows lead from the user to another person through 1 to 3 people, and how many of the people
// the user follows also follow that person.
public sealed record UserConnection(bool Exists, SharedFollows SharedFollows)
{
    public static readonly UserConnection None = new(false, new SharedFollows(0, 0));
}
