namespace Payment.Application.SubscriptionSettlement;

// Which tours a subscriber walked in a period. Exploration knows it, so Infrastructure asks its
// contract and the settlement depends only on this port.
public interface IReachedTours
{
    // Tours in which the buyer reached a key point, from included, to not.
    Task<List<Guid>> GetToursWithReachedKeyPointsAsync(Guid buyerId, DateTime from, DateTime to);
}
