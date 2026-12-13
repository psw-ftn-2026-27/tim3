namespace Payment.Application.TourTrial;

public sealed record TrialOfferDto(Guid TourId, string Name, int PriceInEc, int FreeParts, int DurationInDays);
