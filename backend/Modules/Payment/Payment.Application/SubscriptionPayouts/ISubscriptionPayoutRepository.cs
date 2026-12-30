using Payment.Domain.SubscriptionPayouts;

namespace Payment.Application.SubscriptionPayouts;

public interface ISubscriptionPayoutRepository
{
    // The payouts in which the author has a share.
    Task<List<SubscriptionPayout>> GetWithSharesOfAuthorAsync(Guid authorId);
    Task<List<SubscriptionPayout>> GetAllAsync();
    void Add(SubscriptionPayout payout);
}
