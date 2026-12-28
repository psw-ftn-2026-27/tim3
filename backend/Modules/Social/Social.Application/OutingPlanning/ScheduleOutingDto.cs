namespace Social.Application.OutingPlanning;

// The gathering time is nullable so that a missing time is rejected by the domain instead of becoming midnight.
public sealed record ScheduleOutingDto(
    string Title,
    DateOnly DepartureDate,
    string MeetingPlace,
    TimeOnly? GatheringTime,
    string WhatToBring,
    string Destination,
    List<ScheduleOutingParcelDto> Parcels);
