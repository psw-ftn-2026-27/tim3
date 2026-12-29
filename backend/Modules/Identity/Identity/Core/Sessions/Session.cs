using Shared.Domain;

namespace Identity.Core.Sessions;

// One login in one browser. It lasts as long as it is refreshed, until something ends it.
public sealed class Session : AggregateRoot
{
    private readonly List<RefreshToken> _tokens = [];

    public Guid UserId { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public SessionEndReason? EndReason { get; private set; }
    public IReadOnlyList<RefreshToken> Tokens => _tokens.AsReadOnly();

    private Session() { }

    public Session(Guid userId, string tokenHash, DateTime startedAt) : base(Guid.NewGuid())
    {
        UserId = userId;
        _tokens.Add(new RefreshToken(tokenHash, startedAt));
    }

    // Returns the outcome instead of throwing, because the end caused by a reused token must be
    // saved although the request is rejected.
    public RefreshOutcome Refresh(string tokenHash, string newTokenHash, DateTime moment)
    {
        if (EndReason is not null)
        {
            return OutcomeOfEnd(EndReason.Value);
        }

        var token = _tokens.Single(token => token.Hash == tokenHash);
        if (token.IsReusedTooLateAt(moment))
        {
            End(SessionEndReason.TokenReused, moment);
            return RefreshOutcome.TokenReused;
        }
        if (token.IsExpiredAt(moment))
        {
            return RefreshOutcome.Expired;
        }

        token.Replace(moment);
        _tokens.Add(new RefreshToken(newTokenHash, moment));
        return RefreshOutcome.Renewed;
    }

    // An ended session keeps its first reason.
    public void End(SessionEndReason reason, DateTime moment)
    {
        if (EndReason is not null)
        {
            return;
        }

        EndReason = reason;
        EndedAt = moment;
    }

    private static RefreshOutcome OutcomeOfEnd(SessionEndReason reason)
    {
        return reason switch
        {
            SessionEndReason.LoggedOut => RefreshOutcome.LoggedOut,
            SessionEndReason.PasswordChanged => RefreshOutcome.PasswordChanged,
            SessionEndReason.TokenReused => RefreshOutcome.TokenReused,
            SessionEndReason.Banned => RefreshOutcome.Banned,
            _ => throw new ArgumentOutOfRangeException(nameof(reason))
        };
    }
}
