namespace Recommendations.Core.UserGraph;

// A person the graph links to the user, with the links that lead to them.
public sealed record LinkedUser(Guid UserId, SharedFollows SharedFollows, List<Guid> SharedClubIds);
