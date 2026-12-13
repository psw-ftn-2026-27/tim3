using Exploration.Application.Reviews;
using Exploration.Domain.Reviews;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.Reviews;

internal sealed class ReviewRepository : IReviewRepository
{
    private readonly ExplorationDbContext _dbContext;

    public ReviewRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Review?> GetByTourAndTouristAsync(Guid tourId, Guid touristId)
    {
        return _dbContext.Reviews.FirstOrDefaultAsync(review => review.TourId == tourId && review.TouristId == touristId);
    }

    public void Add(Review review)
    {
        _dbContext.Reviews.Add(review);
    }
}
