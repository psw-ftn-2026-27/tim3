using Payment.Application.Bundles;
using Payment.Application.Products;
using Payment.Domain.Bundles;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Application.BundleAuthoring;

public sealed class BundleAuthoringService
{
    private readonly IBundleRepository _bundles;
    private readonly IProductRepository _products;
    private readonly ITourAvailability _tourAvailability;
    private readonly IUnitOfWork _unitOfWork;

    public BundleAuthoringService(
        IBundleRepository bundles, IProductRepository products, ITourAvailability tourAvailability, IUnitOfWork unitOfWork)
    {
        _bundles = bundles;
        _products = products;
        _tourAvailability = tourAvailability;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateBundleAsync(Guid authorId, SaveBundleDto dto)
    {
        var products = await GetProductsAsync(dto.ProductIds);
        var bundle = new Bundle(authorId, dto.Name, dto.Description, dto.PriceInEc, products);
        _bundles.Add(bundle);
        await _unitOfWork.SaveChangesAsync();
        return bundle.Id;
    }

    public async Task UpdateBundleAsync(Guid authorId, Guid bundleId, SaveBundleDto dto)
    {
        var bundle = await GetBundleAsync(authorId, bundleId);
        var products = await GetProductsAsync(dto.ProductIds);
        bundle.Update(dto.Name, dto.Description, dto.PriceInEc, products);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteBundleAsync(Guid authorId, Guid bundleId)
    {
        var bundle = await GetBundleAsync(authorId, bundleId);
        bundle.EnsureCanBeDeleted();
        _bundles.Delete(bundle);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task PublishBundleAsync(Guid authorId, Guid bundleId)
    {
        var bundle = await GetBundleAsync(authorId, bundleId);
        var products = await GetProductsAsync(bundle.ProductIds);
        var available = await _tourAvailability.GetAvailableTourIdsAsync(products.Select(product => product.TourId));
        bundle.Publish(products, available);
        _products.Add(Product.ForBundle(bundle.Id, bundle.Name, bundle.AuthorId, bundle.PriceInEc));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ArchiveBundleAsync(Guid authorId, Guid bundleId)
    {
        var bundle = await GetBundleAsync(authorId, bundleId);
        bundle.Archive();
        var offer = await _products.GetByBundleIdAsync(bundleId)
            ?? throw new NotFoundException("The product for this bundle was not found.");
        offer.WithdrawFromSale();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Bundle> GetBundleAsync(Guid authorId, Guid bundleId)
    {
        return await _bundles.GetByIdAsync(bundleId, authorId)
            ?? throw new NotFoundException("The bundle was not found.");
    }

    private async Task<List<Product>> GetProductsAsync(IReadOnlyList<Guid> productIds)
    {
        var products = (await _products.GetByIdsAsync(productIds)).ToDictionary(product => product.Id);
        return productIds.Select(id => products.GetValueOrDefault(id)
            ?? throw new NotFoundException("A selected product was not found.")).ToList();
    }
}
