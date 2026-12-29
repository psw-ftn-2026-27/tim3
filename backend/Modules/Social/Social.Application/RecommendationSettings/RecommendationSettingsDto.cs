namespace Social.Application.RecommendationSettings;

// HasOptedOut is true when the user's data is not used for recommendations to others.
public sealed record RecommendationSettingsDto(bool HasOptedOut);
