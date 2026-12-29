namespace Social.Application.ClubChronicle;

// A month in which the club has at least one chronicle entry, with the number of its entries.
public sealed record ChronicleMonthDto(int Year, int Month, int EntryCount);
