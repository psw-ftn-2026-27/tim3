using Games.Domain.ExplorerExperiences;
using Games.Domain.Lobbies;

namespace Games.Domain.Races;

// What solving a challenge in a race needs besides the challenge itself: the race and its lobby, the experience the
// competition awards for the first place, the total experience of the explorer and their teammates, and the explorers
// already rewarded for this competition today. A challenge solved outside a race gets none.
public sealed record CompetitionRun(
    Race Race,
    Lobby Lobby,
    int CompetitionExperience,
    IReadOnlyCollection<ExplorerExperience> MemberExperiences,
    IReadOnlyCollection<Guid> RewardedToday);
