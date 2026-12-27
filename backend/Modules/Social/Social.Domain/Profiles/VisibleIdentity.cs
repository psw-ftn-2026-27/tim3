namespace Social.Domain.Profiles;

// The personal segments a given viewer may see, derived from a Profile's own visibilities.
// A null segment is one the viewer may not see; the name and avatar are always visible (P1)
// and are decided outside this shape.
public sealed record VisibleIdentity(Bio? Bio, ReadinessStatus? ReadinessStatus);
