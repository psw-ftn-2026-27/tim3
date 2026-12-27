namespace Administration.Core.Analytics;

// The value of one part of the chart, a day or a week. Both dates are included.
public sealed record MetricPartDto(DateOnly From, DateOnly To, int Value);
