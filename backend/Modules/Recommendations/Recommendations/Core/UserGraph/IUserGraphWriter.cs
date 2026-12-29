using Exploration.Contracts;
using Payment.Contracts;
using Social.Contracts;

namespace Recommendations.Core.UserGraph;

// Writes the graph that IUserGraph answers from.
public interface IUserGraphWriter
{
    // Replaces the whole graph at once, so nobody sees half of it. Does nothing when the graph is not
    // configured.
    Task ReplaceAsync(
        List<UserFollow> follows,
        List<UserClubMembership> memberships,
        List<TourCompletion> completions,
        List<TourPurchase> purchases);
}
