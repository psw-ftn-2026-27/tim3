using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// Why a slot is not favourable, and the uninterrupted period in which that holds.
public sealed record AssessmentReason
{
    public AssessmentReasonKind Kind { get; }
    public DateTimeOffset From { get; }
    public DateTimeOffset To { get; }

    public AssessmentReason(AssessmentReasonKind kind, DateTimeOffset from, DateTimeOffset to)
    {
        if (to <= from)
        {
            throw new DomainException("A reason's period must end after it starts.");
        }

        Kind = kind;
        From = from;
        To = to;
    }
}
