using Payment.Application.PartnerCampaigns;
using Payment.Application.PartnerSales;
using Payment.Domain.PartnerSales;
using Shared.Domain.Exceptions;

namespace Payment.Application.AuthorPartnerSalesAnalytics;

public sealed class AuthorPartnerSalesAnalyticsQueries
{
    private readonly IPartnerCampaignRepository _campaigns;
    private readonly IPartnerSaleRepository _sales;
    private readonly PartnerSalesStatistics _statistics;

    public AuthorPartnerSalesAnalyticsQueries(
        IPartnerCampaignRepository campaigns, IPartnerSaleRepository sales, PartnerSalesStatistics statistics)
    {
        _campaigns = campaigns;
        _sales = sales;
        _statistics = statistics;
    }

    public async Task<AuthorPartnerSalesAnalyticsDto> GetMyPartnerSalesAnalyticsAsync(
        Guid authorId, DateOnly? from, DateOnly? to, Guid? campaignId)
    {
        var (start, endExclusive) = PartnerSalesStatistics.GetUtcBounds(from, to);
        if (campaignId is Guid selectedCampaign && await _campaigns.GetByIdAsync(selectedCampaign, authorId) is null)
        {
            throw new NotFoundException("The partner campaign was not found.");
        }

        var sales = await _sales.GetByAuthorAsync(authorId, start, endExclusive, campaignId);
        var report = _statistics.AnalyzeForAuthor(sales, start, endExclusive);
        return new AuthorPartnerSalesAnalyticsDto(
            report.Summary.SoldTourCount,
            report.DistinctBuyerCount,
            report.SalesInEc,
            report.AverageSaleInEc,
            report.Summary.CommissionInEc,
            report.SalesAfterCommissionInEc,
            report.Daily.Select(day => new PartnerSalesDayDto(day.Date, day.SalesInEc, day.CommissionInEc)).ToList());
    }
}
