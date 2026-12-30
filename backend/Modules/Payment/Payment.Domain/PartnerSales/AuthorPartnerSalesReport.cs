namespace Payment.Domain.PartnerSales;

public sealed record AuthorPartnerSalesReport(
    PartnerSalesSummary Summary,
    int DistinctBuyerCount,
    long SalesInEc,
    decimal AverageSaleInEc,
    long SalesAfterCommissionInEc,
    IReadOnlyList<PartnerSalesDay> Daily);

public sealed record PartnerSalesDay(DateOnly Date, long SalesInEc, long CommissionInEc);
