using Games.Application.ExplorerClubSelections;
using Social.Contracts;

namespace Games.Application.ClubSelecting;

public sealed class ClubSelectingQueries
{
    private readonly IExplorerClubSelectionRepository _explorerClubSelectionRepository;
    private readonly ISocialApi _socialApi;

    public ClubSelectingQueries(IExplorerClubSelectionRepository explorerClubSelectionRepository, ISocialApi socialApi)
    {
        _explorerClubSelectionRepository = explorerClubSelectionRepository;
        _socialApi = socialApi;
    }

    public async Task<ClubSelectionDto> GetSelectionAsync(Guid explorerId)
    {
        var clubs = await _socialApi.GetClubsOfUserAsync(explorerId);
        var selection = await _explorerClubSelectionRepository.GetByExplorerAsync(explorerId);
        if (selection is null)
        {
            return new ClubSelectionDto(null, ToSelectable(clubs));
        }

        var memberClubIds = clubs.Select(club => club.ClubId).ToList();
        var selectedClub = clubs.SingleOrDefault(club => club.ClubId == selection.ClubId);
        var selected = new SelectedClubDto(
            selection.ClubId, selectedClub?.Name, selection.LockedUntil, selection.IsValid(memberClubIds));
        var selectableClubs = selection.CanChange(memberClubIds, DateTime.UtcNow)
            ? ToSelectable(clubs.Where(club => club.ClubId != selection.ClubId))
            : [];

        return new ClubSelectionDto(selected, selectableClubs);
    }

    private static List<SelectableClubDto> ToSelectable(IEnumerable<UserClub> clubs) =>
        clubs.Select(club => new SelectableClubDto(club.ClubId, club.Name)).ToList();
}
