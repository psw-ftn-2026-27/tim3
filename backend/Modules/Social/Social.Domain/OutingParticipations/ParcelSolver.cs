using Social.Domain.Clubs;
using Social.Domain.Outings;

namespace Social.Domain.OutingParticipations;

// The user who wants to open and solve the gifts of one outing, together with what the parcel rules
// ask about them: the club they act in, the outing, and their participation, null until they first act.
public sealed record ParcelSolver(Club Club, Outing Outing, OutingParticipation? Participation, Guid UserId);
