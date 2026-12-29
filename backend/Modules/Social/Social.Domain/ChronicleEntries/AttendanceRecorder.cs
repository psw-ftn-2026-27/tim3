using Social.Domain.Clubs;
using Social.Domain.Outings;

namespace Social.Domain.ChronicleEntries;

// The user who wants to record the attendance of one outing, together with what the wrap-up rules ask
// about them: the club they act in, the outing, and the entry already recorded from it, if there is one.
public sealed record AttendanceRecorder(Club Club, Outing Outing, ChronicleEntry? ExistingEntry, Guid UserId);
