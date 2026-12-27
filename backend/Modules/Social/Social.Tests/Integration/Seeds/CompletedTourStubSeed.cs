using Exploration.Contracts;
using Shared.Tests;

namespace Social.Tests.Integration.Seeds;

// Which tours each user has completed, standing in for Exploration's completed-tours data across the
// contract boundary. Used only by FakeExplorationApi.GetCompletedToursAsync. FourthExplorer has one
// completed tour; a user absent from here has none (P4).
internal static class CompletedTourStubSeed
{
    public static readonly (Guid UserId, CompletedTour Tour)[] All =
    [
        (WellKnownUsers.FourthExplorer, new CompletedTour(TourStubSeed.PublishedFruskaGora.Id, "Fruška gora", "Srednja")),
    ];
}
