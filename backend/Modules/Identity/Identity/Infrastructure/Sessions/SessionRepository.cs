using Identity.Core.Sessions;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Sessions;

internal sealed class SessionRepository : ISessionRepository
{
    private readonly IdentityModuleDbContext _dbContext;

    public SessionRepository(IdentityModuleDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Session?> GetByTokenHashAsync(string tokenHash)
    {
        return _dbContext.Sessions
            .Include(session => session.Tokens)
            .SingleOrDefaultAsync(session => session.Tokens.Any(token => token.Hash == tokenHash));
    }

    // Without the tokens, which can be many: these sessions are loaded only to be ended.
    public Task<List<Session>> GetActiveByUserAsync(Guid userId)
    {
        return _dbContext.Sessions
            .Where(session => session.UserId == userId && session.EndReason == null)
            .ToListAsync();
    }

    public void Add(Session session)
    {
        _dbContext.Sessions.Add(session);
    }
}
