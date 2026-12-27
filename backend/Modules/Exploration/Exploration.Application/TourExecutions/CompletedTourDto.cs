using Exploration.Domain.Tours;

namespace Exploration.Application.TourExecutions;

public sealed record CompletedTourDto(Guid Id, string Name, TourDifficulty Difficulty);
