namespace Social.Application.Clubs;

// The name of one club, for the ISocialApi contract.
public sealed record ClubNameDto(Guid ClubId, string Name);
