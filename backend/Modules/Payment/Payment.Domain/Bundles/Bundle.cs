using Payment.Domain.Products;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Bundles;

public sealed class Bundle : AggregateRoot
{
    private readonly List<Guid> _productIds = [];
    private long _revision;

    public Guid AuthorId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int PriceInEc { get; private set; }
    public BundleStatus Status { get; private set; }
    public IReadOnlyList<Guid> ProductIds => _productIds.AsReadOnly();

    private Bundle() { }

    public Bundle(Guid authorId, string name, string description, int priceInEc, IReadOnlyList<Product> products)
        : base(Guid.NewGuid())
    {
        if (authorId == Guid.Empty)
        {
            throw new DomainException("A bundle requires an author.");
        }

        AuthorId = authorId;
        SetDetails(name, description, priceInEc, products);
    }

    public void Update(string name, string description, int priceInEc, IReadOnlyList<Product> products)
    {
        EnsureDraft("edited");
        SetDetails(name, description, priceInEc, products);
        _revision++;
    }

    public void Publish(IReadOnlyList<Product> products, IReadOnlySet<Guid> availableTourIds)
    {
        EnsureDraft("published");
        ValidateSelection(PriceInEc, products);

        if (!products.Select(product => product.Id).SequenceEqual(_productIds)
            || products.Count < 2
            || products.Any(product => !availableTourIds.Contains(product.TourId)))
        {
            throw new DomainException("A bundle requires at least two distinct published tours to be published.");
        }

        Status = BundleStatus.Published;
        _revision++;
    }

    public void Archive()
    {
        if (Status != BundleStatus.Published)
        {
            throw new DomainException("Only a published bundle can be archived.");
        }

        Status = BundleStatus.Archived;
        _revision++;
    }

    public void EnsureCanBeDeleted()
    {
        EnsureDraft("deleted");
    }

    private void SetDetails(string name, string description, int priceInEc, IReadOnlyList<Product> products)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A bundle requires a name and a description.");
        }

        ValidateSelection(priceInEc, products);
        Name = name.Trim();
        Description = description.Trim();
        PriceInEc = priceInEc;
        _productIds.Clear();
        _productIds.AddRange(products.Select(product => product.Id));
    }

    private void ValidateSelection(int priceInEc, IReadOnlyList<Product> products)
    {
        if (products.Any(product => product.BundleId is not null || product.AuthorId != AuthorId))
        {
            throw new DomainException("A bundle can contain only tours belonging to its author.");
        }
        if (products.Select(product => product.TourId).Distinct().Count() != products.Count)
        {
            throw new DomainException("A tour can appear only once in a bundle.");
        }
        if (priceInEc < 0 || priceInEc >= products.Sum(product => (long)product.PriceInEc))
        {
            throw new DomainException("The bundle price must be non-negative and lower than the total regular price.");
        }
    }

    private void EnsureDraft(string operation)
    {
        if (Status != BundleStatus.Draft)
        {
            throw new DomainException($"Only a draft bundle can be {operation}.");
        }
    }
}
