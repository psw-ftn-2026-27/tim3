using Exploration.Domain.Tours;

namespace Exploration.Application.VisitPlanning;

// From and To are in the local time of the tour's place, without an offset, like the departure. Both
// are null when the reason is the tour and not the weather.
public sealed record PackingReasonDto(PackingReasonKind Kind, DateTime? From, DateTime? To);
