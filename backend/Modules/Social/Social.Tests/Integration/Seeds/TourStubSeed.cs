namespace Social.Tests.Integration.Seeds;

// The tours FakeExplorationApi answers for, standing in for Exploration across the module
// boundary. A tour exists here only by its ID; Published decides P2 availability. Blogs in
// BlogSeed bind to these IDs, and NonexistentTour is deliberately absent from All.
internal sealed record StubTour(Guid Id, string Name, bool Published);

internal static class TourStubSeed
{
    public static readonly StubTour PublishedFruskaGora =
        new(Guid.Parse("a1111111-1111-1111-1111-111111111111"), "Fruška gora", true);

    public static readonly StubTour PublishedDunav =
        new(Guid.Parse("a2222222-2222-2222-2222-222222222222"), "Dunavska tura", true);

    public static readonly StubTour UnpublishedDraft =
        new(Guid.Parse("a3333333-3333-3333-3333-333333333333"), "Nacrt ture", false);

    public static readonly Guid NonexistentTour = Guid.Parse("a9999999-9999-9999-9999-999999999999");

    public static readonly StubTour[] All = [PublishedFruskaGora, PublishedDunav, UnpublishedDraft];
}
