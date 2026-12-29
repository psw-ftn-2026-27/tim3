using Exploration.Contracts;
using Payment.Contracts;
using Social.Contracts;

namespace Recommendations.Core.UserGraph;

// Follows, club memberships, completed tours and purchases as a graph of IDs. It is a copy that can be
// deleted and rebuilt at any time, never a source of truth.
public interface IUserGraph
{
    // False when no address or password is set, as on a workstation without Neo4j.
    bool IsConfigured { get; }

    // In all three queries the opted-out users are neither offered nor counted, so the answer is the same
    // as if others had no links to them. The asking user's own links are used even when they opted out.

    // Most links first, without people the user already follows: they are often the most linked and
    // would fill the limit. Null when the graph is not configured or does not answer.
    Task<List<LinkedUser>?> FindLinkedUsersAsync(
        Guid userId, IReadOnlyList<Guid> excludedUserIds, IReadOnlyList<Guid> optedOutUserIds, int limit);

    // From each given tour to the tour its users completed first after it, most users first. Null when
    // the graph is not configured or does not answer.
    Task<List<TourTransition>?> FindTourTransitionsAsync(
        IReadOnlyList<Guid> fromTourIds, IReadOnlyList<Guid> optedOutUserIds, int limit);

    // Most buyers first, without tours the user already bought or completed: they would fill the limit.
    // Null when the graph is not configured or does not answer.
    Task<List<Guid>?> FindPopularTourIdsAsync(
        Guid userId, IReadOnlyList<Guid> excludedTourIds, IReadOnlyList<Guid> optedOutUserIds, int limit);

    // Replaces the whole graph at once, so nobody sees half of it.
    Task ReplaceAsync(
        List<UserFollow> follows,
        List<UserClubMembership> memberships,
        List<TourCompletion> completions,
        List<TourPurchase> purchases);
}
