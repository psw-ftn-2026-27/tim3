using Payment.Application.Products;
using Payment.Application.Trials;
using Payment.Domain.Trials;

namespace Payment.Application.TrialAnalytics;

public sealed class TrialAnalyticsQueries
{
    private readonly IProductRepository _products;
    private readonly ITrialRepository _trials;
    private readonly TrialConversionStats _stats;

    public TrialAnalyticsQueries(IProductRepository products, ITrialRepository trials, TrialConversionStats stats)
    {
        _products = products;
        _trials = trials;
        _stats = stats;
    }

    // Whether a trial has expired depends on the moment of reading, so the figures are computed, never stored.
    // A tour is listed when it offers a trial or someone has tried it, also after the offer was withdrawn.
    public async Task<TrialAnalyticsDto> GetMyTrialAnalyticsAsync(Guid authorId)
    {
        var products = await _products.GetToursByAuthorIdAsync(authorId);
        var trials = await _trials.GetByTourIdsAsync(products.Select(product => product.TourId).ToList());
        var trialsByTour = trials.ToLookup(trial => trial.TourId);
        var now = DateTime.UtcNow;

        var tours = products
            .Where(product => product.TrialOffer is not null || trialsByTour.Contains(product.TourId))
            .Select(product => new TourTrialAnalyticsDto(
                product.TourId, product.Name, ToDto(_stats.Calculate(trialsByTour[product.TourId].ToList(), now))))
            .OrderByDescending(tour => tour.Conversion.Started)
            .ThenBy(tour => tour.Name)
            .ToList();
        return new TrialAnalyticsDto(ToDto(_stats.Calculate(trials, now)), tours);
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
