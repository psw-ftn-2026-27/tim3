using Games.Domain.ThematicChallenges;

namespace Games.Application.ThematicChallengeSolving;

// A thematic challenge as the asking explorer solves it. ExperienceGained is the bonus for a completed chain;
// ExperienceEarned is the XP the explorer has gained in it so far, including the bonus once it is solved.
public sealed record ThematicChallengePlayDto(
    Guid Id,
    string Name,
    PlaceKind PlaceKind,
    string PlaceName,
    int ExperienceGained,
    DateTime Deadline,
    bool IsSolved,
    int ExperienceEarned,
    List<ChainChallengeToSolveDto> Chain);
