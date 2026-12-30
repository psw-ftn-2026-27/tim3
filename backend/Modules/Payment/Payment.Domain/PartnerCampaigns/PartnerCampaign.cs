using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PartnerCampaigns;

public sealed class PartnerCampaign : AggregateRoot
{
    private readonly List<Guid> _productIds = [];

    public Guid AuthorId { get; private set; }
    public string Name { get; private set; } = null!;
    public CampaignPeriod Period { get; private set; } = null!;
    public CommissionRate CommissionRate { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public IReadOnlyList<Guid> ProductIds => _productIds.AsReadOnly();

    private PartnerCampaign() { }

    public PartnerCampaign(Guid authorId, string name, CampaignPeriod period, CommissionRate commissionRate,
        IReadOnlyCollection<Guid> productIds, DateTime now) : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A campaign requires a name.");
        }

        if (productIds.Count == 0)
        {
            throw new DomainException("Select at least one tour for the campaign.");
        }

        AuthorId = authorId;
        Name = name.Trim();
        Period = period;
        CommissionRate = commissionRate;
        CreatedAt = now;
        _productIds.AddRange(productIds.Distinct());
    }

    public PartnerCampaignStatus StatusAt(DateTime now) =>
        StatusAt(Period.StartsOn, Period.EndsOn, EndedAt, now);

    public static PartnerCampaignStatus StatusAt(DateOnly startsOn, DateOnly endsOn, DateTime? endedAt, DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        if (endedAt <= now || endsOn < today)
        {
            return PartnerCampaignStatus.Ended;
        }

        return startsOn > today ? PartnerCampaignStatus.Scheduled : PartnerCampaignStatus.Active;
    }

    public void EndEarly(DateTime now)
    {
        if (StatusAt(now) != PartnerCampaignStatus.Active)
        {
            throw new DomainException("Only an active campaign can be ended early.");
        }

        EndedAt = now;
    }
}
