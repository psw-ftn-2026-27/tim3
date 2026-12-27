namespace Social.Contracts;

// Both dates are included.
public sealed record DateRange(DateOnly From, DateOnly To);
