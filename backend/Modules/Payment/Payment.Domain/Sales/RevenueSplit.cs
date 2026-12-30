using Shared.Domain.Exceptions;

namespace Payment.Domain.Sales;

// P1, P3: the author gets 85% of what was paid, rounded down, and the platform the rest. A partner's
// commission comes out of the author's 85%, so the shares always add up to the paid amount.
public sealed record RevenueSplit
{
    public const int AuthorSharePercent = 85;

    public int PaidInEc { get; private init; }
    public int AuthorShareInEc { get; private init; }
    public int PlatformShareInEc { get; private init; }
    public int PartnerCommissionInEc { get; private init; }

    private RevenueSplit() { }

    public RevenueSplit(int paidInEc) : this(paidInEc, 0)
    {
    }

    public RevenueSplit(int paidInEc, int partnerCommissionInEc)
    {
        if (paidInEc < 0)
        {
            throw new DomainException("A paid amount cannot be negative.");
        }

        var authorsPartInEc = (int)((long)paidInEc * AuthorSharePercent / 100);
        if (partnerCommissionInEc < 0 || partnerCommissionInEc > authorsPartInEc)
        {
            throw new DomainException("The partner's commission must fit in the author's share.");
        }

        PaidInEc = paidInEc;
        PartnerCommissionInEc = partnerCommissionInEc;
        AuthorShareInEc = authorsPartInEc - partnerCommissionInEc;
        PlatformShareInEc = paidInEc - authorsPartInEc;
    }
}
