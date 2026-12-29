namespace Exploration.Application.TourSuggesting;

// Suggestion is filled only when the status is Suggested.
public sealed record NextTourDto(NextTourStatus Status, TourSuggestionDto? Suggestion)
{
    public static NextTourDto Suggested(TourSuggestionDto suggestion)
    {
        return new NextTourDto(NextTourStatus.Suggested, suggestion);
    }

    public static NextTourDto NoSuggestion()
    {
        return new NextTourDto(NextTourStatus.NoSuggestion, null);
    }

    public static NextTourDto Unavailable()
    {
        return new NextTourDto(NextTourStatus.Unavailable, null);
    }
}
