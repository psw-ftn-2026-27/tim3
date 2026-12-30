using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Products;

public sealed class Product : AggregateRoot
{
    private long _partnerCampaignRevision;

    public Guid TourId { get; private set; }
    public Guid? BundleId { get; private set; }
    public bool IsWithdrawn { get; private set; }
    public string Name { get; private set; } = null!;
    public Guid AuthorId { get; private set; }
    public int PriceInEc { get; private set; }
    public TrialOffer? TrialOffer { get; private set; }

    private Product() { }

    public Product(Guid tourId, string name, Guid authorId, int priceInEc)
        : this(tourId, null, name, authorId, priceInEc) { }

    public static Product ForBundle(Guid bundleId, string name, Guid authorId, int priceInEc)
    {
        return new Product(Guid.Empty, bundleId, name, authorId, priceInEc);
    }

    private Product(Guid tourId, Guid? bundleId, string name, Guid authorId, int priceInEc) : base(Guid.NewGuid())
    {
        if ((bundleId ?? tourId) == Guid.Empty || authorId == Guid.Empty)
        {
            throw new DomainException("A product must have a source and an owner.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A product requires a name.");
        }

        if (priceInEc < 0)
        {
            throw new DomainException("The product price cannot be negative.");
        }

        TourId = tourId;
        BundleId = bundleId;
        Name = name;
        AuthorId = authorId;
        PriceInEc = priceInEc;
    }

    public void WithdrawFromSale()
    {
        if (BundleId is null)
        {
            throw new DomainException("Only a bundle product can be withdrawn here.");
        }

        IsWithdrawn = true;
    }

    public void EnsureSameOffer(string name, Guid authorId, int priceInEc)
    {
        if (Name != name || AuthorId != authorId || PriceInEc != priceInEc)
        {
            throw new DomainException("A product already exists for this tour. Retry publication with the original tour details and price.");
        }
    }

    public void OfferTrial(Guid authorId, int freeParts)
    {
        EnsureOwner(authorId);
        if (PriceInEc <= 0)
        {
            throw new DomainException("A trial can be offered only for a paid product.");
        }

        TrialOffer = new TrialOffer(freeParts);
    }

    public void WithdrawTrial(Guid authorId)
    {
        EnsureOwner(authorId);

        TrialOffer = null;
    }

    internal void AdvancePartnerCampaignRevision()
    {
        _partnerCampaignRevision++;
    }

    private void EnsureOwner(Guid authorId)
    {
        if (authorId != AuthorId)
        {
            throw new DomainException("Only the owner of the product can change its trial.");
        }
    }
}
