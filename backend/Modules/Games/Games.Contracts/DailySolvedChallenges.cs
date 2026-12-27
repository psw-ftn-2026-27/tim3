namespace Games.Contracts;

// How many times explorers solved a challenge on one day (UTC): quizzes, location challenges and
// social challenges, where each participant of a solved social challenge counts. A thematic
// challenge is not counted separately, because the challenges in its chain already are.
public sealed record DailySolvedChallenges(DateOnly Date, int SolvedChallenges);
