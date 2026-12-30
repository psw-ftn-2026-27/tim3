using Exploration.Domain.Tours;

namespace Exploration.Application.VisitPlanning;

public sealed record PackingItemDto(PackingItemKind Kind, List<PackingReasonDto> Reasons);
