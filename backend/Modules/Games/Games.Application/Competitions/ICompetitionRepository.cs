using Games.Domain.Competitions;

namespace Games.Application.Competitions;

public interface ICompetitionRepository
{
    Task<Competition?> GetByIdAsync(Guid id);
    void Add(Competition competition);
    void Remove(Competition competition);
}
