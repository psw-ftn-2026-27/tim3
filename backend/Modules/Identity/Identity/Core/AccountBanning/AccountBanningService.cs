using Identity.Core.BanHistories;
using Identity.Core.Sessions;
using Microsoft.AspNetCore.Identity;
using Notifications.Contracts;
using Shared.Domain.Exceptions;

namespace Identity.Core.AccountBanning;

public sealed class AccountBanningService
{
    private const string AdministratorRole = "administrator";

    private readonly IBanHistoryRepository _banHistoryRepository;
    private readonly ISessionRepository _sessionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationsApi _notificationsApi;

    public AccountBanningService(IBanHistoryRepository banHistoryRepository, ISessionRepository sessionRepository,
        IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager, INotificationsApi notificationsApi)
    {
        _banHistoryRepository = banHistoryRepository;
        _sessionRepository = sessionRepository;
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _notificationsApi = notificationsApi;
    }

    public async Task BanAsync(Guid userId, Guid administratorId, BanAccountDto dto)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("This account does not exist.");
        var isAdministrator = await _userManager.IsInRoleAsync(user, AdministratorRole);
        var history = await GetOrCreateHistoryAsync(userId);

        var now = DateTime.UtcNow;
        history.Ban(new BanDecision(dto.Duration, dto.Reason, administratorId, now), isAdministrator);
        foreach (var session in await _sessionRepository.GetActiveByUserAsync(userId))
        {
            session.End(SessionEndReason.Banned, now);
        }
        await _unitOfWork.SaveChangesAsync();

        // After the save: if this fails, the ban is in force and the JWT expires within 15 minutes.
        _notificationsApi.CloseConnections(userId);
    }

    public async Task LiftAsync(Guid userId, Guid administratorId)
    {
        var history = await GetOrCreateHistoryAsync(userId);

        history.Lift(administratorId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    // A user about whom nothing was decided has no history yet. A rejected decision saves none.
    private async Task<BanHistory> GetOrCreateHistoryAsync(Guid userId)
    {
        var history = await _banHistoryRepository.GetByUserAsync(userId);
        if (history is null)
        {
            history = new BanHistory(userId);
            _banHistoryRepository.Add(history);
        }
        return history;
    }
}
