namespace Games.Application.ClubSelecting;

// Selected is null when the explorer has not selected a club yet. SelectableClubs holds only the clubs the
// explorer can select now, so it is empty while the selection is locked.
public sealed record ClubSelectionDto(SelectedClubDto? Selected, List<SelectableClubDto> SelectableClubs);
