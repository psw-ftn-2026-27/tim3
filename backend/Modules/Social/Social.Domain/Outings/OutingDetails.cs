using Shared.Domain.Exceptions;

namespace Social.Domain.Outings;

// What the organizer says about the outing. The destination is kept secret from members; the
// application never sends it to the client.
public sealed record OutingDetails
{
    public string Title { get; private init; }
    public DateOnly DepartureDate { get; private init; }
    public string MeetingPlace { get; private init; }
    public TimeOnly GatheringTime { get; private init; }
    public string WhatToBring { get; private init; }
    public string Destination { get; private init; }

    private OutingDetails()
    {
        Title = null!;
        MeetingPlace = null!;
        WhatToBring = null!;
        Destination = null!;
    }

    // P2: the title, the departure date, the meeting place, the gathering time, what to bring and the
    // destination are not empty. Midnight is a valid time, so a missing time arrives as null.
    public OutingDetails(string title, DateOnly departureDate, string meetingPlace, TimeOnly? gatheringTime,
        string whatToBring, string destination)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("An outing requires a title.");
        }
        if (departureDate == default)
        {
            throw new DomainException("An outing requires a departure date.");
        }
        if (string.IsNullOrWhiteSpace(meetingPlace))
        {
            throw new DomainException("An outing requires a meeting place.");
        }
        if (gatheringTime is null)
        {
            throw new DomainException("An outing requires a gathering time.");
        }
        if (string.IsNullOrWhiteSpace(whatToBring))
        {
            throw new DomainException("An outing requires a note on what to bring.");
        }
        if (string.IsNullOrWhiteSpace(destination))
        {
            throw new DomainException("An outing requires a destination.");
        }

        Title = title;
        DepartureDate = departureDate;
        MeetingPlace = meetingPlace;
        GatheringTime = gatheringTime.Value;
        WhatToBring = whatToBring;
        Destination = destination;
    }
}
