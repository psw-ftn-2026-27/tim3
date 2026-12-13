namespace Payment.Contracts;

// The trial of one tour as one buyer sees it: the number of free parts the tour offers (null when
// it offers no trial) and the buyer's own trial, if any. ExpiresAt is set when the buyer has a trial.
public sealed record TrialStatus(int? OfferedFreeParts, TrialState State, DateTime? ExpiresAt);
