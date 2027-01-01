using Payment.Application.Products;
using Payment.Application.Sales;
using Payment.Application.SubscriptionPayouts;
using Payment.Application.Trials;
using Payment.Domain.Earnings;
using Payment.Domain.Products;
using Payment.Domain.Trials;

namespace Payment.Application.EarningsAnalytics;

public sealed class EarningsAnalyticsQueries
{
    private readonly IProductRepository _products;
    private readonly ITrialRepository _trials;
    private readonly ISaleRepository _sales;
    private readonly ISubscriptionPayoutRepository _payouts;
    private readonly TrialConversionStats _stats;
    private readonly EarningsSummary _summary;

    public EarningsAnalyticsQueries(
        IProductRepository products,
        ITrialRepository trials,
        ISaleRepository sales,
        ISubscriptionPayoutRepository payouts,
        TrialConversionStats stats,
        EarningsSummary summary)
    {
        _products = products;
        _trials = trials;
        _sales = sales;
        _payouts = payouts;
        _stats = stats;
        _summary = summary;
    }

    // The author's share of each record is a rule of the domain, so the records are loaded and summed by
    // EarningsSummary instead of in SQL. An author's records are few, so this stays in memory.
    public async Task<EarningsDto> GetMyEarningsAsync(Guid authorId)
    {
        var products = await _products.GetByAuthorIdAsync(authorId);
        var sales = await _sales.GetByAuthorIdAsync(authorId);
        var payouts = await _payouts.GetWithSharesOfAuthorAsync(authorId);
        var earnings = _summary.ForAuthor(authorId, sales, payouts, products);

        var productsById = products.ToDictionary(product => product.Id);
        var rows = earnings.Products
            .Select(row => ToDto(row, productsById[row.ProductId]))
            .OrderByDescending(row => row.TotalInEc)
            .ThenBy(row => row.Name)
            .ToList();
        return new EarningsDto(
            earnings.TotalInEc,
            earnings.TourSalesInEc,
            earnings.BundleSalesInEc,
            earnings.EpicSubscriptionsInEc,
            earnings.SaleCount,
            earnings.AverageSaleInEc,
            rows,
            await GetTrialsAsync(products.Where(product => product.BundleId is null).ToList()));
    }

    // Whether a trial has expired depends on the moment of reading, so the figures are computed, never stored.
    // A tour is listed when it offers a trial or someone has tried it, also after the offer was withdrawn.
    private async Task<TrialAnalyticsDto> GetTrialsAsync(List<Product> tourProducts)
    {
        var trials = await _trials.GetByTourIdsAsync(tourProducts.Select(product => product.TourId).ToList());
        var trialsByTour = trials.ToLookup(trial => trial.TourId);
        var now = DateTime.UtcNow;

        var tours = tourProducts
            .Where(product => product.TrialOffer is not null || trialsByTour.Contains(product.TourId))
            .Select(product => new TourTrialAnalyticsDto(
                product.TourId, product.Name, ToDto(_stats.Calculate(trialsByTour[product.TourId].ToList(), now))))
            .OrderByDescending(tour => tour.Conversion.Started)
            .ThenBy(tour => tour.Name)
            .ToList();
        return new TrialAnalyticsDto(ToDto(_stats.Calculate(trials, now)), tours);
    }

    private static ProductEarningsDto ToDto(ProductEarnings row, Product product)
    {
        return new ProductEarningsDto(
            row.ProductId,
            product.BundleId is null ? product.TourId : null,
            product.BundleId,
            product.Name,
            row.TourSalesInEc,
            row.BundleSalesInEc,
            row.EpicSubscriptionsInEc,
            row.TotalInEc);
    }

    private static TrialConversionDto ToDto(TrialConversion conversion)
    {
        return new TrialConversionDto(
            conversion.Started,
            conversion.Converted,
            conversion.Expired,
            conversion.Active,
            conversion.ConversionRate,
            conversion.AverageTimeToPurchase?.TotalHours);
    }
}
