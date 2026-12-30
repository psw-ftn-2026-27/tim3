using Exploration.Domain.Tours;

namespace Exploration.Application.VisitPlanning;

// From and To are in the local time of the tour's place, without an offset, like the departure.
public sealed record AssessmentReasonDto(AssessmentReasonKind Kind, DateTime From, DateTime To);
