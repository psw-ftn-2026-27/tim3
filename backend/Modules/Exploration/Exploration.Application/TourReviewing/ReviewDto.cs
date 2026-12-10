namespace Exploration.Application.TourReviewing;

public sealed record ReviewDto(
    Guid Id,
    Guid TouristId,
    string TouristName,
    int Rating,
    string Comment,
    List<string> Images,
    DateTime CreatedAt,
    DateTime? LastEditedAt,
    double CompletionPercentage,
    bool IsMine);
