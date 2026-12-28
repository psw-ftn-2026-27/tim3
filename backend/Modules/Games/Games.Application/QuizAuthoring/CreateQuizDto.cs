using Games.Application.Chains;

namespace Games.Application.QuizAuthoring;

public sealed record CreateQuizDto(string Title, string Description, int ExperiencePoints, ChainMembershipDto? ChainMembership = null);
