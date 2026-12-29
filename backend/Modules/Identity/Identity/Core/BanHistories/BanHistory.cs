using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Identity.Core.BanHistories;

// All bans of one user, because a new ban depends on the earlier ones. Whether the user is banned is
// never stored: a ban ends by itself when its time passes.
public sealed class BanHistory : AggregateRoot
{
    private readonly List<Ban> _bans = [];
    // Changes with every decision, so of two made at the same moment only one is saved.
    private long _revision;

    public Guid UserId { get; private set; }
    public IReadOnlyList<Ban> Bans => _bans.AsReadOnly();

    private BanHistory() { }

    public BanHistory(Guid userId) : base(Guid.NewGuid())
    {
        UserId = userId;
    }

    // Roles are not part of this aggregate, so the caller says whether the user is an administrator.
    public void Ban(bool isAdministrator, BanDuration duration, string reason, Guid bannedBy, DateTime moment)
    {
        if (isAdministrator)
        {
            throw new DomainException("An administrator cannot be banned.");
        }
        if (ActiveBanAt(moment) is not null)
        {
            throw new DomainException("This account is already banned.");
        }

        _bans.Add(new Ban(duration, reason, bannedBy, moment));
        _revision++;
    }

    public void Lift(Guid liftedBy, DateTime moment)
    {
        var ban = ActiveBanAt(moment) ?? throw new DomainException("This account is not banned.");

        ban.Lift(liftedBy, moment);
        _revision++;
    }

    public Ban? ActiveBanAt(DateTime moment)
    {
        return _bans.SingleOrDefault(ban => ban.IsActiveAt(moment));
    }
}
