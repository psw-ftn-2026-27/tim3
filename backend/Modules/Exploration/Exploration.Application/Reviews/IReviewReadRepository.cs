using Exploration.Application.TourReviewing;

namespace Exploration.Application.Reviews;

public interface IReviewReadRepository
{
    Task<TourReviewsDto> GetByTourAsync(Guid tourId);
}
