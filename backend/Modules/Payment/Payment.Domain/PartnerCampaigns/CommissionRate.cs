using Shared.Domain.Exceptions;

namespace Payment.Domain.PartnerCampaigns;

public sealed record CommissionRate
{
    public int Percent { get; private init; }

    private CommissionRate() { }

    public CommissionRate(int percent)
    {
        if (percent is < 1 or > 30)
        {
            throw new DomainException("The commission must be a whole percentage from 1% to 30%.");
        }

        Percent = percent;
    }

    public int CalculateInEc(int amountInEc) => (int)Math.Floor((decimal)amountInEc * Percent / 100);
}
