using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PartnerCollections;

public sealed class PartnerCollection : AggregateRoot
{
    private readonly List<Guid> _productIds = [];
    private long _revision;

    public Guid PartnerId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public PartnerCollectionStatus Status { get; private set; }
    public Guid? PublicCode { get; private set; }
    public IReadOnlyList<Guid> ProductIds => _productIds.AsReadOnly();

    private PartnerCollection() { }

    public PartnerCollection(Guid partnerId, string name, string description) : base(Guid.NewGuid())
    {
        if (partnerId == Guid.Empty)
        {
            throw new DomainException("A collection requires an owner.");
        }

        PartnerId = partnerId;
        SetDetails(name, description);
    }

    public void UpdateDetails(string name, string description)
    {
        EnsureEditable();
        SetDetails(name, description);
        _revision++;
    }

    internal void AddRecommendation(Guid productId)
    {
        EnsureEditable();
        if (_productIds.Contains(productId))
        {
            throw new DomainException("The tour is already in this collection.");
        }

        _productIds.Add(productId);
        _revision++;
    }

    public void RemoveRecommendation(Guid productId)
    {
        EnsureEditable();
        var index = GetRecommendationIndex(productId);
        if (Status == PartnerCollectionStatus.Published && _productIds.Count == 1)
        {
            throw new DomainException("A published collection must contain at least one recommendation.");
        }

        _productIds.RemoveAt(index);
        _revision++;
    }

    public void MoveRecommendation(Guid productId, PartnerRecommendationDirection direction)
    {
        EnsureEditable();
        var index = GetRecommendationIndex(productId);
        var destination = direction switch
        {
            PartnerRecommendationDirection.Up => index - 1,
            PartnerRecommendationDirection.Down => index + 1,
            _ => throw new DomainException("Choose a valid direction for the recommendation.")
        };

        if (destination < 0 || destination >= _productIds.Count)
        {
            throw new DomainException("The recommendation cannot move in that direction.");
        }

        (_productIds[index], _productIds[destination]) = (_productIds[destination], _productIds[index]);
        _revision++;
    }

    public void Publish()
    {
        if (Status != PartnerCollectionStatus.Draft)
        {
            throw new DomainException("Only a draft collection can be published.");
        }

        if (_productIds.Count == 0)
        {
            throw new DomainException("Add at least one recommendation before publishing.");
        }

        PublicCode = Guid.NewGuid();
        Status = PartnerCollectionStatus.Published;
        _revision++;
    }

    public void Withdraw()
    {
        if (Status != PartnerCollectionStatus.Published)
        {
            throw new DomainException("Only a published collection can be withdrawn.");
        }

        Status = PartnerCollectionStatus.Withdrawn;
        _revision++;
    }

    private void EnsureEditable()
    {
        if (Status == PartnerCollectionStatus.Withdrawn)
        {
            throw new DomainException("A withdrawn collection cannot be edited.");
        }
    }

    private int GetRecommendationIndex(Guid productId)
    {
        var index = _productIds.IndexOf(productId);
        return index >= 0 ? index : throw new NotFoundException("The recommendation was not found.");
    }

    private void SetDetails(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A collection requires a name and a description.");
        }

        Name = name.Trim();
        Description = description.Trim();
    }
}
