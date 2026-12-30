using Recommendations.Contracts;
using Shared.Tests;

namespace Social.Tests.Integration.Seeds;

// How users are connected, standing in for the graph of Recommendations. Used only by
// FakeRecommendationsApi; a pair absent from here has no connection.
// ThirdExplorer already follows FourthExplorer, but the graph still offers a connection.
// SixthExplorer follows nobody in Social, so what the graph answers about FourthExplorer
// and ThirdExplorer is shown.
// For Explorer and ThirdExplorer the graph is not available.
internal static class UserConnectionStubSeed
{
    public static readonly (Guid UserId, Guid OtherUserId, UserConnectionLookup Lookup)[] All =
    [
        (WellKnownUsers.SixthExplorer, WellKnownUsers.FourthExplorer, UserConnectionLookup.SharedFollows(3)),
        (WellKnownUsers.SixthExplorer, WellKnownUsers.ThirdExplorer, UserConnectionLookup.Distant()),
        (WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer, UserConnectionLookup.SharedFollows(3)),
        (WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer, UserConnectionLookup.Unavailable())
    ];
}
