using Social.Domain.ChronicleEntries;

namespace Social.Application.ClubActivity;

// BusiestMonth is the first day of the month with the most outings, or null when there are none.
public sealed record ClubActivityDto(
    int TotalOutings,
    int OutingsInLastThreeMonths,
    double AverageParticipants,
    List<ActiveMemberDto> MostActiveMembers,
    DateOnly? BusiestMonth,
    ActivityRating Rating);
