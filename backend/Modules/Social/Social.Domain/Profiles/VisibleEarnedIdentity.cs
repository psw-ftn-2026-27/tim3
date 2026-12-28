namespace Social.Domain.Profiles;

// Which earned segments a given viewer may see, derived from a Profile's own segment
// visibilities. The earned data itself lives in other modules; this only says whether each
// segment is shown. A false flag means the viewer may not see that segment.
public sealed record VisibleEarnedIdentity(bool ShowCompletedTours, bool ShowAchievements);
