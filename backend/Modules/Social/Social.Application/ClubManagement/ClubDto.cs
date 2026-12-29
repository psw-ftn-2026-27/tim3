namespace Social.Application.ClubManagement;

// IsMember tells whether the signed-in user is a member of the club, the owner included.
public sealed record ClubDto(
    Guid Id,
    Guid OwnerId,
    string Name,
    string Description,
    List<string> Images,
    bool IsMember);
