using Payment.Application.Products;

namespace Payment.Application.TourOffering;

public sealed class TourOfferingQueries
{
    private readonly IProductReadRepository _productReadRepository;

    public TourOfferingQueries(IProductReadRepository productReadRepository)
    {
        _productReadRepository = productReadRepository;
    }

    public Task<int?> GetTrialFreePartsAsync(Guid tourId)
    {
        return _productReadRepository.GetTrialFreePartsAsync(tourId);
    }
}
