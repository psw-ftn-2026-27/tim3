namespace Social.Contracts;

// One user is a member of a club; the owner is a member too. Identifiers only.
public sealed record UserClubMembership(Guid ClubId, Guid UserId);
