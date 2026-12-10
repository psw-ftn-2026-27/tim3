namespace Payment.Domain.Trials;

// Whether a trial has expired depends on the moment it is read, so the figures are computed over loaded trials.
// The same calculation gives the figures of one tour and of all the author's tours together.
public sealed class TrialConversionStats
{
    public TrialConversion Calculate(IReadOnlyCollection<Trial> trials, DateTime moment)
    {
        var converted = trials.Where(trial => trial.StatusAt(moment) == TrialPhase.Converted).ToList();
        var expiredCount = trials.Count(trial => trial.StatusAt(moment) == TrialPhase.Expired);
        var activeCount = trials.Count(trial => trial.StatusAt(moment) == TrialPhase.Active);

        // P5: active trials have not ended, so they do not count towards the rate.
        var endedCount = converted.Count + expiredCount;
        double? conversionRate = endedCount == 0 ? null : (double)converted.Count / endedCount;

        // P6: only converted trials have a time to purchase.
        TimeSpan? averageTimeToPurchase = converted.Count == 0
            ? null
            : TimeSpan.FromTicks((long)converted.Average(trial => (trial.ConvertedAt!.Value - trial.StartedAt).Ticks));

        return new TrialConversion(
            trials.Count, converted.Count, expiredCount, activeCount, conversionRate, averageTimeToPurchase);
    }
}
