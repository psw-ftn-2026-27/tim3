namespace Social.Application.OutingPlanning;

// P9: the destination and the puzzles are not read, so they cannot reach the client.
public sealed record OutingAnnouncementRowDto(
    Guid Id,
    string Title,
    DateOnly DepartureDate,
    string MeetingPlace,
    TimeOnly GatheringTime,
    string WhatToBring);
