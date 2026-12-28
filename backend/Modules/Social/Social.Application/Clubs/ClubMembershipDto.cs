namespace Social.Application.Clubs;

// One membership in a club (owner included), for the ISocialApi contract.
public sealed record ClubMembershipDto(Guid ClubId, Guid UserId);
