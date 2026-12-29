namespace Exploration.Domain.Tours;

// The IDs of the tours each source offers, the best one first.
public sealed record NextTourCandidates(
    List<Guid> CommonNext,
    List<Guid> NewestBySameAuthor,
    List<Guid> MostPopular);
