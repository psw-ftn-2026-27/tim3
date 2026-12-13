using Payment.Application.Products;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Application.TourOffering;

public sealed class TourOfferingService
{
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TourOfferingService(IProductRepository productRepository, IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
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

    public async Task OfferTrialAsync(Guid tourId, Guid authorId, int freeParts)
    {
        var product = await GetProductAsync(tourId);

        product.OfferTrial(authorId, freeParts);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task WithdrawTrialAsync(Guid tourId, Guid authorId)
    {
        var product = await GetProductAsync(tourId);

        product.WithdrawTrial(authorId);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Product> GetProductAsync(Guid tourId)
    {
        var product = await _productRepository.GetByTourIdAsync(tourId);
        if (product is null)
        {
            throw new NotFoundException($"Tour {tourId} has no product.");
        }
        return product;
    }
}
