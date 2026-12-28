using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Social.Domain.OutingParticipations;

// What one club member does with the parcels of one outing. The outing and the member are referenced
// by their IDs; whether the member may open a parcel or answer is checked by ParcelSolving, which sees
// the club and the outing. Each member has a participation of their own, so members answering at the
// same time do not change the same row.
public sealed class OutingParticipation : AggregateRoot
{
    public Guid OutingId { get; private set; }
    public Guid MemberId { get; private set; }
    public DateOnly? InvitationDismissedOn { get; private set; }
    private readonly List<ParcelProgress> _progress = [];
    public IReadOnlyList<ParcelProgress> Progress => _progress;

    private OutingParticipation() { }

    public OutingParticipation(Guid outingId, Guid memberId)
        : base(Guid.NewGuid())
    {
        OutingId = outingId;
        MemberId = memberId;
    }

    // P7: opening a parcel is remembered; opening it again changes nothing.
    public void OpenParcel(DateOnly day)
    {
        var progress = GetOrCreateProgress(day);
        if (progress.IsOpened)
        {
            return;
        }

        Replace(progress, progress.Opened());
    }

    // P6: the number of attempts is not limited, but a solved puzzle is not answered again.
    // P7: every attempt is remembered, and a wrong one also as a wrong attempt.
    public void RecordAnswer(DateOnly day, bool isCorrect)
    {
        var progress = GetOrCreateProgress(day);
        if (progress.IsSolved)
        {
            throw new DomainException("This puzzle is already solved.");
        }

        Replace(progress, progress.Answered(isCorrect));
    }

    // P4: the invitation dismissed today is not shown again today.
    public void DismissInvitation(DateOnly today)
    {
        InvitationDismissedOn = today;
    }

    // P4: the member is invited while today's parcel is not opened and the invitation was not dismissed today.
    public bool ShouldInviteOn(DateOnly today)
    {
        var isTodaysParcelOpened = _progress.Any(progress => progress.Day == today && progress.IsOpened);
        return !isTodaysParcelOpened && InvitationDismissedOn != today;
    }

    private ParcelProgress GetOrCreateProgress(DateOnly day)
    {
        var progress = _progress.FirstOrDefault(existing => existing.Day == day);
        if (progress is not null)
        {
            return progress;
        }

        progress = new ParcelProgress(day);
        _progress.Add(progress);
        return progress;
    }

    private void Replace(ParcelProgress current, ParcelProgress changed)
    {
        _progress.Remove(current);
        _progress.Add(changed);
    }
}
