namespace Identity.Core.BanHistories;

public interface IBanHistoryRepository
{
    Task<BanHistory?> GetByUserAsync(Guid userId);
    void Add(BanHistory history);
}
