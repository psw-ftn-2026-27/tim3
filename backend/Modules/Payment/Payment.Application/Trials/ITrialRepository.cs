using Payment.Domain.Trials;

namespace Payment.Application.Trials;

public interface ITrialRepository
{
    Task<Trial?> GetAsync(Guid buyerId, Guid tourId);
    Task<List<Trial>> GetByBuyerAsync(Guid buyerId, List<Guid> tourIds);
    Task<List<Trial>> GetByTourIdsAsync(List<Guid> tourIds);
    void Add(Trial trial);
}
