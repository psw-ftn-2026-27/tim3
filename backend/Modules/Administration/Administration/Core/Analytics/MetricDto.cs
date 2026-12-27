namespace Administration.Core.Analytics;

// ChangePercent is null when the previous value is 0, because the comparison is then not possible.
public sealed record MetricDto(int Value, int PreviousValue, double? ChangePercent, List<MetricPartDto> Parts);
