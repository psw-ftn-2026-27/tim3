namespace Recommendations.Contracts;

// What the user chose about the use of their own data for recommendations to others.
public sealed record UserRecommendationSettings(bool HasOptedOut);
