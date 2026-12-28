namespace Social.Application.OutingPlanning;

// P9: the announcement carries no destination and no puzzles, not even for the organizer.
// CanCancel is true for an owner or a moderator before the departure day.
public sealed record OutingAnnouncementDto(
    Guid Id,
    string Title,
    DateOnly DepartureDate,
    string MeetingPlace,
    TimeOnly GatheringTime,
    string WhatToBring,
    bool CanCancel);
