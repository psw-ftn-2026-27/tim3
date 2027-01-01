using Games.Domain.Quizzes;

namespace Games.Application.ConquestChallengeAuthoring;

public sealed record ConquestQuizDto(Guid Id, string Title, QuizStatus Status);
