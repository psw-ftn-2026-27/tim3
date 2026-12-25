namespace Payment.Contracts;

// What was sold on one day (UTC). Revenue is what was paid for tours and bundles after discounts,
// including the part paid by a gift card. A tour obtained through a bundle counts as sold.
public sealed record DailySales(DateOnly Date, int RevenueInEc, int SoldTours);
