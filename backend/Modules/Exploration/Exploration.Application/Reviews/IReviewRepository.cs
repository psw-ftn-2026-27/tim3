using Exploration.Domain.Reviews;

namespace Exploration.Application.Reviews;

public interface IReviewRepository
{
    Task<Review?> GetByTourAndTouristAsync(Guid tourId, Guid touristId);
    void Add(Review review);
}
