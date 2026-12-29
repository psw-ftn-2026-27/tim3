namespace Social.Application.OutingClosing;

// IsRecorded is true once an entry was recorded from the outing; the page then links to the chronicle
// instead of showing the attendance form.
public sealed record OutingWrapUpDto(
    Guid OutingId,
    string Title,
    DateOnly DepartureDate,
    string Destination,
    int GiftCount,
    OutingStatisticsDto Statistics,
    List<WrapUpMemberDto> Members,
    bool IsRecorded);
