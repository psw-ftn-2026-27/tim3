namespace Social.Application.Clubs;

// A club a user belongs to, with all its member IDs (owner included), for the ISocialApi contract.
public sealed record UserClubDto(Guid ClubId, string Name, List<Guid> MemberIds);
