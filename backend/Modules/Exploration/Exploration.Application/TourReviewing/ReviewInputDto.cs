namespace Exploration.Application.TourReviewing;

public sealed record ReviewInputDto(int Rating, string Comment, List<string> Images);
