namespace Recommendations.Contracts;

// Two tours that users often complete one after the other, right after the tour that was asked about.
public sealed record TourPath(Guid SecondTourId, Guid ThirdTourId);
