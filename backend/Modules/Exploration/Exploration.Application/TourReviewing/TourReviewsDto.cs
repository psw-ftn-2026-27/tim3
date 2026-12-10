namespace Exploration.Application.TourReviewing;

public sealed record TourReviewsDto(
    double? AverageRating,
    int ReviewCount,
    List<RatingCountDto> RatingCounts,
    List<ReviewDto> Reviews);
