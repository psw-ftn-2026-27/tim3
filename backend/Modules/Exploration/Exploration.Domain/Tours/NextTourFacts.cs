namespace Exploration.Domain.Tours;

// What decides whether a tour may be suggested to the tourist, as it is at this moment. A tour without
// an author here is not published.
public sealed record NextTourFacts(
    Guid TouristId,
    Dictionary<Guid, Guid> AuthorsOfPublishedTours,
    List<Guid> PurchasedTourIds,
    List<Guid> CompletedTourIds,
    List<Guid> DismissedTourIds);
