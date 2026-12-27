namespace Social.Contracts;

// A club a user belongs to: its ID, name, and the IDs of all its members, the owner included.
public sealed record UserClub(Guid ClubId, string Name, List<Guid> MemberIds);
