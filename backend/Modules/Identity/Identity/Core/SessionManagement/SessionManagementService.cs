using Identity.Core.BanHistories;
using Identity.Core.Sessions;
using Microsoft.AspNetCore.Identity;

namespace Identity.Core.SessionManagement;

public sealed class SessionManagementService
{
    private readonly ISessionRepository _sessionRepository;
    private readonly IBanHistoryRepository _banHistoryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtTokenFactory _tokenFactory;

    public SessionManagementService(ISessionRepository sessionRepository, IBanHistoryRepository banHistoryRepository,
        IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager, JwtTokenFactory tokenFactory)
    {
        _sessionRepository = sessionRepository;
        _banHistoryRepository = banHistoryRepository;
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _tokenFactory = tokenFactory;
    }

    // Called only after the user has proved who they are, so a ban may be explained to them.
    public async Task<SessionStartResult> StartAsync(ApplicationUser user)
    {
        var now = DateTime.UtcNow;
        var ban = await GetActiveBanAsync(user.Id, now);
        if (ban is not null)
        {
            return new SessionStartResult(null, new ActiveBan(ban.Reason, ban.BannedUntil));
        }

        var refreshToken = RefreshTokenSecret.Generate();
        var session = new Session(user.Id, RefreshTokenSecret.Hash(refreshToken), now);

        _sessionRepository.Add(session);
        await _unitOfWork.SaveChangesAsync();

        return new SessionStartResult(await CreateTokensAsync(user, session, refreshToken), null);
    }

    public async Task<SessionRefreshResult> RefreshAsync(string refreshToken)
    {
        var tokenHash = RefreshTokenSecret.Hash(refreshToken);
        var session = await _sessionRepository.GetByTokenHashAsync(tokenHash);
        if (session is null)
        {
            return new SessionRefreshResult(RefreshOutcome.SessionNotFound, null);
        }

        var now = DateTime.UtcNow;
        await EndSessionIfBannedAsync(session, now);

        var newRefreshToken = RefreshTokenSecret.Generate();
        var outcome = session.Refresh(tokenHash, RefreshTokenSecret.Hash(newRefreshToken), now);
        // Saved for a rejection too: a ban or a reused token may have just ended the session.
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

    // A session started at the same moment as the ban was not there for the ban to end.
    // The caller saves.
    private async Task EndSessionIfBannedAsync(Session session, DateTime now)
    {
        if (await GetActiveBanAsync(session.UserId, now) is not null)
        {
            session.End(SessionEndReason.Banned, now);
        }
    }

    private async Task<Ban?> GetActiveBanAsync(Guid userId, DateTime now)
    {
        var history = await _banHistoryRepository.GetByUserAsync(userId);
        return history?.ActiveBanAt(now);
    }

    // The roles are read every time, so a refreshed JWT carries the current ones.
    private async Task<SessionTokens> CreateTokensAsync(ApplicationUser user, Session session, string refreshToken)
    {
        var accessToken = _tokenFactory.CreateToken(user, await _userManager.GetRolesAsync(user));
        var hash = RefreshTokenSecret.Hash(refreshToken);
        return new SessionTokens(accessToken, refreshToken, session.Tokens.Single(token => token.Hash == hash).ExpiresAt);
    }
}
