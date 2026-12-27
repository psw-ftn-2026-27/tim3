using Games.Domain.Competitions;

namespace Games.Application.CompetitionAuthoring;

public sealed record CompetitionSummaryDto(
    Guid Id,
    string Name,
    CompetitionType Type,
    int ExperienceGained,
    CompetitionStatus Status);
