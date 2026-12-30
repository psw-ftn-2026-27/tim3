namespace Games.Application.ClubSelecting;

// Name is null when the selection is no longer valid, because Social does not return that club.
public sealed record SelectedClubDto(Guid Id, string? Name, DateTime LockedUntil, bool IsValid);
