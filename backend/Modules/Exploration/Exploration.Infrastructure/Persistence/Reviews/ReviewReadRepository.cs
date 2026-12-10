using Exploration.Application.Reviews;
using Exploration.Application.TourReviewing;
using Exploration.Domain.Reviews;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.Reviews;

internal sealed class ReviewReadRepository : IReviewReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public ReviewReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The author names are not Exploration's to tell, so they are left empty here and filled in
    // by the queries class, together with whether the review is the asking user's.
    public async Task<TourReviewsDto> GetByTourAsync(Guid tourId)
    {
        var tourReviews = _dbContext.Reviews.Where(review => review.TourId == tourId);

        var averageRating = await tourReviews.Select(review => (double?)review.Rating.Value).AverageAsync();
        var countsByRating = await tourReviews
            .GroupBy(review => review.Rating.Value)
            .Select(group => new { Rating = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Rating, group => group.Count);
        var reviews = await tourReviews
            .OrderByDescending(review => review.CreatedAt)
            .Select(review => new ReviewDto(
                review.Id,
                review.TouristId,
                "",
                review.Rating.Value,
                review.Comment,
                review.Images.Select(image => image.Address).ToList(),
                review.CreatedAt,
                review.LastEditedAt,
                review.CompletionPercentage,
                false))
            .ToListAsync();

        // Every rating is listed, including those no review gave.
        var ratingCounts = Enumerable.Range(Rating.Lowest, Rating.Highest - Rating.Lowest + 1)
            .Select(rating => new RatingCountDto(rating, countsByRating.GetValueOrDefault(rating)))
            .ToList();

        return new TourReviewsDto(averageRating, reviews.Count, ratingCounts, reviews);
    }
}
