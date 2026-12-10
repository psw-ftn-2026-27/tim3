using Shared.Tests;

namespace Social.Tests.Integration.Seeds;

// Which users have completed which tour, standing in for Exploration's completion data across the
// contract boundary. Used only by FakeExplorationApi.GetTourCompletersAsync. On PublishedFruskaGora,
// Explorer and ThirdExplorer have completed it; SecondExplorer has not.
internal static class TourCompletionStubSeed
{
    public static readonly (Guid TourId, Guid UserId)[] All =
    [
        (TourStubSeed.PublishedFruskaGora.Id, WellKnownUsers.Explorer),
        (TourStubSeed.PublishedFruskaGora.Id, WellKnownUsers.ThirdExplorer),
    ];
}
