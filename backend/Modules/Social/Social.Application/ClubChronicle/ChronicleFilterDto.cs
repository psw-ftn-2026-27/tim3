using Social.Domain.ChronicleEntries;

namespace Social.Application.ClubChronicle;

// The optional filter of the chronicle, bound from the query string; no kind means every entry.
public sealed record ChronicleFilterDto(EntryKind? Kind);
