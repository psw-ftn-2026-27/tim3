using Games.Application.Quizzes;
using Games.Domain.Quizzes;

namespace Games.Application.ConquestChallengeAuthoring;

// What the queries need to find the neighbourhood of a quiz. Location is null while the quiz has none.
public sealed record LocatedQuizDto(Guid Id, string Title, QuizStatus Status, bool IsForConquest, LocationDto? Location);
