using Games.Domain.ThematicChallenges;

namespace Games.Domain.ThematicChallengeParticipations;

// What solving a challenge from a chain needs besides the challenge itself: its thematic challenge, the explorer's
// participation in it and the IDs of every challenge in the chain. The quiz, location challenge and social
// challenge get it as one value; a challenge outside a chain gets none.
public sealed record ThematicChallengeChain(
    ThematicChallenge ThematicChallenge,
    ThematicChallengeParticipation Participation,
    IReadOnlyCollection<Guid> ChallengeIds);
