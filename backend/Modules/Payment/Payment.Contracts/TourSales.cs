namespace Payment.Contracts;

// Revenue is what was paid for the tour bought on its own, after discounts, including the part paid by a
// gift card. A tour obtained through a bundle counts as sold but brings no revenue here.
public sealed record TourSales(Guid TourId, long RevenueInEc, int SoldTours);
