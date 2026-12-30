using Shared.Domain.Exceptions;

namespace Payment.Domain.PartnerSales;

public sealed class PartnerSalesStatistics
{
    public static (DateTime Start, DateTime EndExclusive) GetUtcBounds(DateOnly? from, DateOnly? to)
    {
        if (from is not DateOnly firstDay || to is not DateOnly lastDay)
        {
            throw new DomainException("Enter both the start date and the end date.");
        }

        if (firstDay > lastDay)
        {
            throw new DomainException("The start date cannot be after the end date.");
        }

        if (lastDay.DayNumber - firstDay.DayNumber + 1 > 366)
        {
            throw new DomainException("The reporting period cannot exceed 366 calendar days.");
        }

        var start = firstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var endExclusive = lastDay == DateOnly.MaxValue
            ? lastDay.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc)
            : lastDay.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        return (start, endExclusive);
    }

    public PartnerSalesSummary Summarize(IEnumerable<PartnerSale> sales)
    {
        var soldTourCount = 0;
        var commissionInEc = 0L;
        foreach (var sale in sales)
        {
            soldTourCount++;
            commissionInEc += sale.CommissionInEc;
        }

        return new PartnerSalesSummary(soldTourCount, commissionInEc);
    }

    public AuthorPartnerSalesReport AnalyzeForAuthor(
        IReadOnlyCollection<PartnerSale> sales, DateTime start, DateTime endExclusive)
    {
        var summary = Summarize(sales);
        var salesInEc = sales.Sum(sale => (long)sale.FinalPriceInEc);
        var distinctBuyerCount = sales.Select(sale => sale.BuyerId).Distinct().Count();
        var averageSaleInEc = summary.SoldTourCount == 0 ? 0m : (decimal)salesInEc / summary.SoldTourCount;
        var salesByDay = sales.ToLookup(sale => DateOnly.FromDateTime(sale.PurchasedAt));
        var daily = new List<PartnerSalesDay>();
        var firstDay = DateOnly.FromDateTime(start);
        var lastDay = DateOnly.FromDateTime(endExclusive.AddTicks(-1));

        for (var dayNumber = firstDay.DayNumber; dayNumber <= lastDay.DayNumber; dayNumber++)
        {
            var date = DateOnly.FromDayNumber(dayNumber);
            var daySales = salesByDay[date];
            daily.Add(new PartnerSalesDay(
                date, daySales.Sum(sale => (long)sale.FinalPriceInEc), Summarize(daySales).CommissionInEc));
        }

        return new AuthorPartnerSalesReport(summary, distinctBuyerCount, salesInEc, averageSaleInEc,
            salesInEc - summary.CommissionInEc, daily);
    }
}
