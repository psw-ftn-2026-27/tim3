using Social.Contracts;

namespace Recommendations.Core.UserGraph;

// Follows and club memberships as a graph of IDs. It is a copy that can be deleted and rebuilt at
// any time, never a source of truth.
public interface IUserGraph
{
    // False when no address or password is set, as on a workstation without Neo4j.
    bool IsConfigured { get; }

    // Most links first, without people the user already follows: they are often the most linked and
    // would fill the limit. Null when the graph is not configured or does not answer.
    Task<List<LinkedUser>?> FindLinkedUsersAsync(Guid userId, IReadOnlyList<Guid> excludedUserIds, int limit);

    // Replaces the whole graph at once, so nobody sees half of it.
    Task ReplaceAsync(List<UserFollow> follows, List<UserClubMembership> memberships);
}
