namespace Exploration.Domain.Tours;

// The answer for a slot: its assessment, or the reason there is none. Built only through the methods
// below, so an assessment is present exactly when the status is Assessed.
public sealed record AssessmentResult
{
    public AssessmentStatus Status { get; }
    public SlotAssessment? Assessment { get; }

    private AssessmentResult(AssessmentStatus status, SlotAssessment? assessment)
    {
        Status = status;
        Assessment = assessment;
    }

    public static AssessmentResult DeparturePassed()
    {
        return new AssessmentResult(AssessmentStatus.DeparturePassed, null);
    }

    public static AssessmentResult NotYetAvailable()
    {
        return new AssessmentResult(AssessmentStatus.NotYetAvailable, null);
    }

    public static AssessmentResult PartlyCovered()
    {
        return new AssessmentResult(AssessmentStatus.PartlyCovered, null);
    }

    public static AssessmentResult Assessed(SlotAssessment assessment)
    {
        return new AssessmentResult(AssessmentStatus.Assessed, assessment);
    }
}
