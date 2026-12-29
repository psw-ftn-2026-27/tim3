using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Recommendations.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourSuggesting;

public sealed class TourSuggestingQueries
{
    private readonly ITourExecutionReadRepository _tourExecutionReadRepository;
    private readonly ITourReadRepository _tourReadRepository;
    private readonly NextTourPolicy _nextTourPolicy;
    private readonly IRecommendationsApi _recommendationsApi;
    private readonly IPaymentApi _paymentApi;

    public TourSuggestingQueries(
        ITourExecutionReadRepository tourExecutionReadRepository,
        ITourReadRepository tourReadRepository,
        NextTourPolicy nextTourPolicy,
        IRecommendationsApi recommendationsApi,
        IPaymentApi paymentApi)
    {
        _tourExecutionReadRepository = tourExecutionReadRepository;
        _tourReadRepository = tourReadRepository;
        _nextTourPolicy = nextTourPolicy;
        _recommendationsApi = recommendationsApi;
        _paymentApi = paymentApi;
    }

    // The links Recommendations answers from may be a little old, so everything that must hold at this
    // moment (P3) is read here and checked by the policy.
    public async Task<NextTourDto> GetNextTourAsync(Guid touristId, Guid executionId)
    {
        var completedTourId = await _tourExecutionReadRepository.GetCompletedTourIdAsync(touristId, executionId)
            ?? throw new NotFoundException("Completed tour is unavailable.");
        var lookup = await _recommendationsApi.GetTourCandidatesAsync(touristId, completedTourId);
        if (lookup.Status == TourLookupStatus.Unavailable)
        {
            return NextTourDto.Unavailable();
        }

        var candidates = new NextTourCandidates(
            lookup.CommonNextTours.Select(tour => tour.TourId).ToList(),
            await _tourReadRepository.GetNewestPublishedIdsBySameAuthorAsync(completedTourId),
            lookup.PopularTourIds);
        var published = await GetPublishedAsync(
            [.. candidates.CommonNext, .. candidates.NewestBySameAuthor, .. candidates.MostPopular]);
        var facts = await GetFactsAsync(touristId, lookup.DismissedTourIds, published);
        var nextTour = _nextTourPolicy.Choose(candidates, facts);
        if (nextTour is null)
        {
            return NextTourDto.NoSuggestion();
        }

        var pathLookup = await _recommendationsApi.GetTourPathsAsync(nextTour.TourId);
        if (pathLookup.Status == TourLookupStatus.Unavailable)
        {
            return NextTourDto.Unavailable();
        }

        return NextTourDto.Suggested(new TourSuggestionDto(
            nextTour.TourId,
            published[nextTour.TourId].Name,
            nextTour.Reason,
            GetUserCount(nextTour, lookup),
            await GetPathAsync(nextTour.TourId, pathLookup.Paths, facts)));
    }

    private async Task<NextTourFacts> GetFactsAsync(
        Guid touristId, List<Guid> dismissedTourIds, Dictionary<Guid, PublishedCandidateDto> published)
    {
        var purchasedTourIds = await _paymentApi.GetPurchasedTourIdsAsync(touristId);
        var completedTours = await _tourExecutionReadRepository.GetCompletedToursAsync(touristId);
        return new NextTourFacts(
            touristId,
            GetAuthors(published),
            purchasedTourIds,
            completedTours.Select(tour => tour.Id).ToList(),
            dismissedTourIds);
    }

    // The most frequent path the tourist may see, or an empty one.
    private async Task<List<TourNameDto>> GetPathAsync(Guid nextTourId, List<TourPath> paths, NextTourFacts facts)
    {
        var tourIdsByPath = paths
            .Select(path => new List<Guid> { nextTourId, path.SecondTourId, path.ThirdTourId })
            .ToList();
        var published = await GetPublishedAsync(tourIdsByPath.SelectMany(tourIds => tourIds).Distinct().ToList());
        var pathFacts = facts with { AuthorsOfPublishedTours = GetAuthors(published) };

        var visiblePath = tourIdsByPath.FirstOrDefault(tourIds => _nextTourPolicy.CanShowPath(tourIds, pathFacts)) ?? [];
        return visiblePath.Select(tourId => new TourNameDto(tourId, published[tourId].Name)).ToList();
    }

    private async Task<Dictionary<Guid, PublishedCandidateDto>> GetPublishedAsync(List<Guid> tourIds)
    {
        var tours = await _tourReadRepository.GetPublishedCandidatesAsync(tourIds);
        return tours.ToDictionary(tour => tour.Id);
    }

    private static Dictionary<Guid, Guid> GetAuthors(Dictionary<Guid, PublishedCandidateDto> published)
    {
        return published.Values.ToDictionary(tour => tour.Id, tour => tour.AuthorId);
    }

    private static int? GetUserCount(NextTour nextTour, TourCandidateLookup lookup)
    {
        return nextTour.Reason == NextTourReason.CommonNext
            ? lookup.CommonNextTours.First(tour => tour.TourId == nextTour.TourId).UserCount
            : null;
    }
}
