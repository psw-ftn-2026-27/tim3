using Payment.Domain.Trials;

namespace Payment.Application.Trials;

public interface ITrialRepository
{
    Task<Trial?> GetAsync(Guid buyerId, Guid tourId);
    void Add(Trial trial);
}
