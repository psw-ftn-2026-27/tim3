using Exploration.Domain.Tours;

namespace Exploration.Application.Tours;

public sealed record TourNameAndStatusDto(Guid Id, string Name, TourStatus Status);
