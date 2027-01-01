using Exploration.Contracts;
using Payment.Application.SubscriptionSettlement;

namespace Payment.Infrastructure.Exploration;

internal sealed class ReachedTours : IReachedTours
{
    private readonly IExplorationApi _exploration;

    public ReachedTours(IExplorationApi exploration)
    {
        _exploration = exploration;
    }

    public Task<List<Guid>> GetToursWithReachedKeyPointsAsync(Guid buyerId, DateTime from, DateTime to)
    {
        return _exploration.GetToursWithReachedKeyPointsAsync(buyerId, from, to);
    }
}
