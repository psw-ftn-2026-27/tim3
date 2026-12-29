namespace Exploration.Domain.Tours;

// Which tour a tourist is offered after a completed one. The rules span tours, the tourist's completed
// runs, purchases and dismissals, so they live here rather than in a single tour.
public sealed class NextTourPolicy
{
    // P1: a tour often completed next comes before the newest one by the same author, and that one
    // before the most popular one. Null when no source has an allowed tour.
    public NextTour? Choose(NextTourCandidates candidates, NextTourFacts facts)
    {
        return ChooseFrom(candidates.CommonNext, NextTourReason.CommonNext, facts)
            ?? ChooseFrom(candidates.NewestBySameAuthor, NextTourReason.NewestBySameAuthor, facts)
            ?? ChooseFrom(candidates.MostPopular, NextTourReason.MostPopular, facts);
    }

    // P3 holds for every tour of the path, not only for the suggested one.
    public bool CanShowPath(List<Guid> tourIds, NextTourFacts facts)
    {
        return tourIds.All(tourId => CanSuggest(tourId, facts));
    }

    private static NextTour? ChooseFrom(List<Guid> tourIds, NextTourReason reason, NextTourFacts facts)
    {
        return tourIds
            .Where(tourId => CanSuggest(tourId, facts))
            .Select(tourId => new NextTour(tourId, reason))
            .FirstOrDefault();
    }

    // P3. The tour just completed is among the completed ones.
    private static bool CanSuggest(Guid tourId, NextTourFacts facts)
    {
        return facts.AuthorsOfPublishedTours.TryGetValue(tourId, out var authorId)
            && authorId != facts.TouristId
            && !facts.PurchasedTourIds.Contains(tourId)
            && !facts.CompletedTourIds.Contains(tourId)
            && !facts.DismissedTourIds.Contains(tourId);
    }
}
