using Identity.Core.Sessions;
using Microsoft.AspNetCore.Identity;

namespace Identity.Core.SessionManagement;

public sealed class SessionManagementService
{
    private readonly ISessionRepository _sessionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtTokenFactory _tokenFactory;

    public SessionManagementService(ISessionRepository sessionRepository, IUnitOfWork unitOfWork,
        UserManager<ApplicationUser> userManager, JwtTokenFactory tokenFactory)
    {
        _sessionRepository = sessionRepository;
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _tokenFactory = tokenFactory;
    }

    public async Task<SessionTokens> StartAsync(ApplicationUser user)
    {
        var refreshToken = RefreshTokenSecret.Generate();
        var session = new Session(user.Id, RefreshTokenSecret.Hash(refreshToken), DateTime.UtcNow);

        _sessionRepository.Add(session);
        await _unitOfWork.SaveChangesAsync();

        return await CreateTokensAsync(user, session, refreshToken);
    }

    public async Task<SessionRefreshResult> RefreshAsync(string refreshToken)
    {
        var tokenHash = RefreshTokenSecret.Hash(refreshToken);
        var session = await _sessionRepository.GetByTokenHashAsync(tokenHash);
        if (session is null)
        {
            return new SessionRefreshResult(RefreshOutcome.SessionNotFound, null);
        }

        var newRefreshToken = RefreshTokenSecret.Generate();
        var outcome = session.Refresh(tokenHash, RefreshTokenSecret.Hash(newRefreshToken), DateTime.UtcNow);
        // Saved for a rejection too: a reused token may have just ended the session.
        await _unitOfWork.SaveChangesAsync();
        if (outcome != RefreshOutcome.Renewed)
        {
            return new SessionRefreshResult(outcome, null);
        }

        var user = await _userManager.FindByIdAsync(session.UserId.ToString())
            ?? throw new InvalidOperationException("A session belongs to a user who does not exist.");
        return new SessionRefreshResult(outcome, await CreateTokensAsync(user, session, newRefreshToken));
    }

    // A token that no session has leaves nothing to end, and the user is logged out either way.
    public async Task EndAsync(string refreshToken)
    {
        var session = await _sessionRepository.GetByTokenHashAsync(RefreshTokenSecret.Hash(refreshToken));

        session?.End(SessionEndReason.LoggedOut, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task EndAllAsync(Guid userId)
    {
        var sessions = await _sessionRepository.GetActiveByUserAsync(userId);

        var now = DateTime.UtcNow;
        foreach (var session in sessions)
        {
            session.End(SessionEndReason.PasswordChanged, now);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    // The roles are read every time, so a refreshed JWT carries the current ones.
    private async Task<SessionTokens> CreateTokensAsync(ApplicationUser user, Session session, string refreshToken)
    {
        var accessToken = _tokenFactory.CreateToken(user, await _userManager.GetRolesAsync(user));
        var hash = RefreshTokenSecret.Hash(refreshToken);
        return new SessionTokens(accessToken, refreshToken, session.Tokens.Single(token => token.Hash == hash).ExpiresAt);
    }
}
