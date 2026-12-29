namespace Social.Application.OutingPlanning;

// P9: the announcement carries no destination and no puzzles, not even for the organizer.
// CanCancel is true for an owner or a moderator before the departure day. CanWrapUp is true for an owner
// or a moderator while the outing awaits its wrap-up, which on the departure day is the scheduled outing.
public sealed record OutingAnnouncementDto(
    Guid Id,
    string Title,
    DateOnly DepartureDate,
    string MeetingPlace,
    TimeOnly GatheringTime,
    string WhatToBring,
    bool CanCancel,
    bool CanWrapUp);
