using Exploration.Domain.Tours;

namespace Exploration.Application.VisitPlanning;

// The assessment is present only when the status is Assessed.
public sealed record AssessmentResultDto(AssessmentStatus Status, SlotAssessmentDto? Assessment);
