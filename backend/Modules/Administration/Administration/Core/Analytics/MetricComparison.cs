namespace Administration.Core.Analytics;

public sealed record MetricComparison
{
    public int Current { get; }
    public int Previous { get; }

    // Null when the previous value is 0, because the comparison is then not possible.
    public double? ChangePercent => Previous == 0 ? null : (Current - Previous) * 100.0 / Previous;

    public MetricComparison(int current, int previous)
    {
        Current = current;
        Previous = previous;
    }
}
