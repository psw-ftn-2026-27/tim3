using Games.Application.ExplorerClubSelections;
using Games.Domain.ExplorerClubSelections;
using Social.Contracts;

namespace Games.Application.ClubSelecting;

public sealed class ClubSelectingService
{
    private readonly IExplorerClubSelectionRepository _explorerClubSelectionRepository;
    private readonly ISocialApi _socialApi;
    private readonly IUnitOfWork _unitOfWork;

    public ClubSelectingService(
        IExplorerClubSelectionRepository explorerClubSelectionRepository,
        ISocialApi socialApi,
        IUnitOfWork unitOfWork)
    {
        _explorerClubSelectionRepository = explorerClubSelectionRepository;
        _socialApi = socialApi;
        _unitOfWork = unitOfWork;
    }

    public async Task SelectClubAsync(Guid explorerId, Guid clubId)
    {
        var clubs = await _socialApi.GetClubsOfUserAsync(explorerId);
        var memberClubIds = clubs.Select(club => club.ClubId).ToList();
        var selection = await _explorerClubSelectionRepository.GetByExplorerAsync(explorerId);
        var now = DateTime.UtcNow;

        if (selection is null)
        {
            _explorerClubSelectionRepository.Add(new ExplorerClubSelection(explorerId, clubId, memberClubIds, now));
        }
        else
        {
            selection.ChangeClub(clubId, memberClubIds, now);
        }
        await _unitOfWork.SaveChangesAsync();
    }
}
