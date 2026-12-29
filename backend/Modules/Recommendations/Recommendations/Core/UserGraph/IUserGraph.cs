namespace Recommendations.Core.UserGraph;

// Follows, club memberships, completed tours and purchases as a graph of IDs. It is a copy that can be
// deleted and rebuilt at any time, never a source of truth.
public interface IUserGraph
{
    // In all queries the opted-out users are neither offered nor counted, so the answer is the same
    // as if others had no links to them. The asking user's own links are used even when they opted out.

    // Most links first, without people the user already follows: they are often the most linked and
    // would fill the limit. Null when the graph is not configured or does not answer.
    Task<List<LinkedUser>?> FindLinkedUsersAsync(
        Guid userId, IReadOnlyList<Guid> excludedUserIds, IReadOnlyList<Guid> optedOutUserIds, int limit);

    // The shortest way over follows from the user to the other person through 1 to 3 people. A direct
    // follow is ignored. Null when the graph is not configured or does not answer.
    Task<UserConnection?> FindConnectionAsync(
        Guid userId, Guid otherUserId, IReadOnlyList<Guid> optedOutUserIds);

    // From each given tour to the tour its users completed first after it, most users first. Null when
    // the graph is not configured or does not answer.
    Task<List<TourTransition>?> FindTourTransitionsAsync(
        IReadOnlyList<Guid> fromTourIds, IReadOnlyList<Guid> optedOutUserIds, int limit);

    // Most buyers first, without tours the user already bought or completed: they would fill the limit.
    // Null when the graph is not configured or does not answer.
    Task<List<Guid>?> FindPopularTourIdsAsync(
        Guid userId, IReadOnlyList<Guid> excludedTourIds, IReadOnlyList<Guid> optedOutUserIds, int limit);
}
