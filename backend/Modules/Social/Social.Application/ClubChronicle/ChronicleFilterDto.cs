using Social.Domain.ChronicleEntries;

namespace Social.Application.ClubChronicle;

// The optional filter of the chronicle, bound from the query string. No kind means every entry; a
// month is picked with both its year and its number; text is looked for in the title and the place,
// whatever the case of its letters. A filter left out does not narrow the chronicle.
public sealed record ChronicleFilterDto(EntryKind? Kind, int? Year, int? Month, string? Text);
