namespace Identity.Core.Sessions;

public interface ISessionRepository
{
    Task<Session?> GetByTokenHashAsync(string tokenHash);
    Task<List<Session>> GetActiveByUserAsync(Guid userId);
    void Add(Session session);
}
