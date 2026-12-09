using Payment.Application.Bundles;
using Payment.Application.Products;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Application.TourOffering;

public sealed class TourOfferingService
{
    private readonly IProductRepository _productRepository;
    private readonly IBundleRepository _bundles;
    private readonly IUnitOfWork _unitOfWork;

    public TourOfferingService(IProductRepository productRepository, IBundleRepository bundles, IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _bundles = bundles;
        _unitOfWork = unitOfWork;
    }

    public async Task CreateProductAsync(Guid tourId, string name, Guid authorId, int priceInEc)
    {
        var existingProduct = await _productRepository.GetByTourIdAsync(tourId);
        if (existingProduct is not null)
        {
            existingProduct.EnsureSameOffer(name, authorId, priceInEc);
            return;
        }

        _productRepository.Add(new Product(tourId, name, authorId, priceInEc));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ArchiveBundlesContainingTourAsync(Guid tourId)
    {
        var product = await _productRepository.GetByTourIdAsync(tourId);
        if (product is null)
        {
            return;
        }

        var bundles = await _bundles.GetPublishedContainingProductAsync(product.Id);
        if (bundles.Count == 0)
        {
            return;
        }

        var offers = (await _productRepository.GetBundleOffersAsync(bundles.Select(bundle => bundle.Id).ToList()))
            .ToDictionary(offer => offer.BundleId!.Value);
        foreach (var bundle in bundles)
        {
            var offer = offers.GetValueOrDefault(bundle.Id)
                ?? throw new NotFoundException("The product for a bundle was not found.");
            bundle.Archive();
            offer.WithdrawFromSale();
        }

        await _unitOfWork.SaveChangesAsync();
    }
}
