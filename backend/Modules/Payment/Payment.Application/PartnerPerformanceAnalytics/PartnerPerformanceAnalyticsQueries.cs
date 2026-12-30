using Payment.Application.PartnerCollections;
using Payment.Application.PartnerSales;
using Payment.Domain.PartnerSales;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Application.PartnerPerformanceAnalytics;

public sealed class PartnerPerformanceAnalyticsQueries
{
    private readonly IPartnerSaleRepository _sales;
    private readonly IPartnerCollectionReadRepository _collections;
    private readonly PartnerSalesStatistics _statistics;

    public PartnerPerformanceAnalyticsQueries(
        IPartnerSaleRepository sales, IPartnerCollectionReadRepository collections, PartnerSalesStatistics statistics)
    {
        _sales = sales;
        _collections = collections;
        _statistics = statistics;
    }

    public async Task<PartnerPerformanceDto> GetMyPartnerPerformanceAsync(
        Guid partnerId, DateOnly? from, DateOnly? to, Guid? collectionId, int page, int pageSize)
    {
        var (start, endExclusive) = PartnerSalesStatistics.GetUtcBounds(from, to);
        var names = collectionId is Guid selectedCollection
            ? await _collections.GetNamesAsync(partnerId, [selectedCollection])
            : null;
        if (names is { Count: 0 })
        {
            throw new NotFoundException("The collection was not found.");
        }

        var sales = await _sales.GetByPartnerAsync(partnerId, start, endExclusive, collectionId);
        var summary = _statistics.Summarize(sales);
        var salesByCollection = sales.GroupBy(sale => sale.CollectionId).ToList();
        names ??= await _collections.GetNamesAsync(partnerId, salesByCollection.Select(group => group.Key).ToArray());

        var size = Math.Clamp(pageSize, 1, 100);
        var offset = (int)Math.Min((Math.Max(1, page) - 1L) * size, int.MaxValue);
        var rows = salesByCollection
            .OrderBy(group => names[group.Key], StringComparer.Ordinal)
            .ThenBy(group => group.Key)
            .Skip(offset).Take(size)
            .Select(group =>
            {
                var totals = _statistics.Summarize(group);
                return new PartnerCollectionPerformanceDto(group.Key, names[group.Key], totals.SoldTourCount, totals.CommissionInEc);
            })
            .ToList();

        return new PartnerPerformanceDto(summary.SoldTourCount, summary.CommissionInEc,
            new PageResult<PartnerCollectionPerformanceDto>(rows, salesByCollection.Count));
    }
}
