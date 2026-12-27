using Exploration.Contracts;
using Games.Contracts;
using Payment.Contracts;
using Shared.Domain;
using Social.Contracts;

namespace Administration.Core.Analytics;

public sealed class AnalyticsQueries
{
    private readonly IPaymentApi _paymentApi;
    private readonly IExplorationApi _explorationApi;
    private readonly IGamesApi _gamesApi;
    private readonly ISocialApi _socialApi;

    public AnalyticsQueries(
        IPaymentApi paymentApi,
        IExplorationApi explorationApi,
        IGamesApi gamesApi,
        ISocialApi socialApi)
    {
        _paymentApi = paymentApi;
        _explorationApi = explorationApi;
        _gamesApi = gamesApi;
        _socialApi = socialApi;
    }

    public async Task<SalesDto> GetSalesAsync(DateOnly from, DateOnly to)
    {
        var period = CreatePeriod(from, to);

        var days = await _paymentApi.GetDailySalesAsync(period.GetPrevious().From, period.To);

        return new SalesDto(
            CreateMetric(period, range => days.Where(day => range.Contains(day.Date)).Sum(day => day.RevenueInEc)),
            CreateMetric(period, range => days.Where(day => range.Contains(day.Date)).Sum(day => day.SoldTours)));
    }

    public async Task<TourActivityDto> GetTourActivityAsync(DateOnly from, DateOnly to)
    {
        var period = CreatePeriod(from, to);

        var days = await _explorationApi.GetDailyTourActivityAsync(period.GetPrevious().From, period.To);

        return new TourActivityDto(
            CreateMetric(period, range => days.Where(day => range.Contains(day.Date)).Sum(day => day.StartedTours)),
            CreateMetric(period, range => days.Where(day => range.Contains(day.Date)).Sum(day => day.CompletedTours)));
    }

    public async Task<ChallengesDto> GetChallengesAsync(DateOnly from, DateOnly to)
    {
        var period = CreatePeriod(from, to);

        var days = await _gamesApi.GetDailySolvedChallengesAsync(period.GetPrevious().From, period.To);

        return new ChallengesDto(
            CreateMetric(period, range => days.Where(day => range.Contains(day.Date)).Sum(day => day.SolvedChallenges)));
    }

    // A club active on several days counts once, so Social counts every range instead of the days
    // being added up here.
    public async Task<ClubsDto> GetClubsAsync(DateOnly from, DateOnly to)
    {
        var period = CreatePeriod(from, to);
        // The only part of a one-day period is the period itself, so it is asked for once.
        var ranges = period.GetParts()
            .Append(period)
            .Append(period.GetPrevious())
            .Select(ToDateRange)
            .Distinct()
            .ToList();

        var counts = await _socialApi.GetActiveClubCountsAsync(ranges);

        var activeClubs = counts.ToDictionary(count => count.Range, count => count.ActiveClubs);
        return new ClubsDto(CreateMetric(period, range => activeClubs[ToDateRange(range)]));
    }

    // Exploration is asked only about the purchased tours, so a run without a purchase never gets here.
    public async Task<FunnelDto> GetFunnelAsync(DateOnly from, DateOnly to)
    {
        var period = CreatePeriod(from, to);

        var purchases = await _paymentApi.GetTourPurchasesAsync(period.From, period.To);
        var runTimes = await _explorationApi.GetTourRunTimesAsync(
            purchases.Select(purchase => new UserTour(purchase.BuyerId, purchase.TourId)).ToList());

        var funnel = new Funnel(purchases, runTimes);
        return new FunnelDto(
            funnel.Purchased,
            funnel.Started,
            funnel.Completed,
            funnel.StartedPercent,
            funnel.CompletedPercent,
            funnel.BiggestLoss,
            funnel.AverageHoursToStart,
            funnel.AverageHoursToCompletion);
    }

    // Revenue and completion come from different modules, so the tours are divided into pages only here,
    // after the conditions and the order are applied.
    public async Task<PageResult<TourPerformanceDto>> SearchToursAsync(TourSearchDto search)
    {
        var period = CreatePeriod(search.From, search.To);
        var criteria = new TourSearchCriteria(
            search.MinRevenueInEc, search.MinCompletionPercent, search.SortBy, search.Descending);

        var runs = await _explorationApi.SearchTourRunCountsAsync(search.Name ?? "", period.From, period.To);
        var sales = await _paymentApi.GetTourSalesAsync(
            runs.Select(tour => tour.TourId).ToList(), period.From, period.To);

        var salesByTour = sales.ToDictionary(tour => tour.TourId);
        var tours = criteria.Apply(runs.Select(tour => new TourPerformance(tour, salesByTour[tour.TourId])));

        var page = Math.Max(search.Page, 1);
        var pageSize = Math.Clamp(search.PageSize, 1, 100);
        var offset = (int)Math.Min((page - 1L) * pageSize, int.MaxValue);
        var items = tours.Skip(offset).Take(pageSize).Select(ToDto).ToList();
        return new PageResult<TourPerformanceDto>(items, tours.Count);
    }

    // The contracts count days in UTC, so today is the UTC date as well.
    private static Period CreatePeriod(DateOnly from, DateOnly to)
    {
        return new Period(from, to, DateOnly.FromDateTime(DateTime.UtcNow));
    }

    // getValue returns the value of the metric for the period, the previous period or a chart part.
    private static MetricDto CreateMetric(Period period, Func<Period, int> getValue)
    {
        var comparison = new MetricComparison(getValue(period), getValue(period.GetPrevious()));
        var parts = period.GetParts()
            .Select(part => new MetricPartDto(part.From, part.To, getValue(part)))
            .ToList();

        return new MetricDto(comparison.Current, comparison.Previous, comparison.ChangePercent, parts);
    }

    private static TourPerformanceDto ToDto(TourPerformance tour)
    {
        return new TourPerformanceDto(
            tour.TourId, tour.Name, tour.Status, tour.RevenueInEc, tour.SoldTours, tour.CompletionPercent);
    }

    private static DateRange ToDateRange(Period period)
    {
        return new DateRange(period.From, period.To);
    }
}
