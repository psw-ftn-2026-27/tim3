namespace Payment.Application.AuthorPartnerSalesAnalytics;

public sealed record AuthorPartnerSalesAnalyticsDto(
    int SoldTourCount,
    int DistinctBuyerCount,
    long SalesInEc,
    decimal AverageSaleInEc,
    long CommissionInEc,
    long SalesAfterCommissionInEc,
    IReadOnlyList<PartnerSalesDayDto> Daily);

public sealed record PartnerSalesDayDto(DateOnly Date, long SalesInEc, long CommissionInEc);
