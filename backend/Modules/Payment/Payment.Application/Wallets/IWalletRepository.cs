using Payment.Domain.Wallets;

namespace Payment.Application.Wallets;

public interface IWalletRepository
{
    Task<Wallet?> GetByUserIdAsync(Guid userId);
    Task<List<Wallet>> GetByUserIdsAsync(List<Guid> userIds);
    void Add(Wallet wallet);
}
