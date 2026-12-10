using Exploration.Application.Reviews;
using Exploration.Application.Tours;
using Identity.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourReviewing;

public sealed class TourReviewingQueries
{
    private const string UnknownUserName = "Unknown user";

    private readonly IReviewReadRepository _reviewReadRepository;
    private readonly ITourReadRepository _tourReadRepository;
    private readonly IPaymentApi _paymentApi;
    private readonly IIdentityApi _identityApi;

    public TourReviewingQueries(
        IReviewReadRepository reviewReadRepository,
        ITourReadRepository tourReadRepository,
        IPaymentApi paymentApi,
        IIdentityApi identityApi)
    {
        _reviewReadRepository = reviewReadRepository;
        _tourReadRepository = tourReadRepository;
        _paymentApi = paymentApi;
        _identityApi = identityApi;
    }

    // The reviews are visible to whoever sees the tour: anyone for a published tour, the author
    // always, and a buyer otherwise. Payment is asked last, only when nothing else allows it.
    public async Task<TourReviewsDto> GetTourReviewsAsync(Guid tourId, Guid userId)
    {
        var authorId = await _tourReadRepository.GetAuthorIdAsync(tourId);
        var isVisible = authorId is not null
            && (authorId == userId
                || await _tourReadRepository.IsPublishedAsync(tourId)
                || await _paymentApi.OwnsTourAsync(userId, tourId));
        if (!isVisible)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        var tourReviews = await _reviewReadRepository.GetByTourAsync(tourId);
        var touristIds = tourReviews.Reviews.Select(review => review.TouristId).Distinct().ToList();
        var names = await _identityApi.GetDisplayNamesAsync(touristIds);
        var namesById = names.ToDictionary(name => name.UserId, name => name.DisplayName);

        var reviews = tourReviews.Reviews
            .Select(review => review with
            {
                TouristName = namesById.GetValueOrDefault(review.TouristId, UnknownUserName),
                IsMine = review.TouristId == userId
            })
            .ToList();
        return tourReviews with { Reviews = reviews };
    }
}
