using Shared.Domain.Exceptions;

namespace Payment.Domain.PartnerCampaigns;

public sealed record CampaignPeriod
{
    public DateOnly StartsOn { get; private init; }
    public DateOnly EndsOn { get; private init; }

    private CampaignPeriod() { }

    public CampaignPeriod(DateOnly startsOn, DateOnly endsOn)
    {
        if (endsOn < startsOn)
        {
            throw new DomainException("A campaign cannot end before it starts.");
        }

        StartsOn = startsOn;
        EndsOn = endsOn;
    }

    public bool Contains(DateOnly date) => StartsOn <= date && date <= EndsOn;

    public bool Overlaps(CampaignPeriod other) => StartsOn <= other.EndsOn && other.StartsOn <= EndsOn;
}
