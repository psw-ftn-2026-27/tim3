namespace Administration.Core.Analytics;

// A percentage or an average that cannot be calculated is null. BiggestLoss is null when nothing is lost.
public sealed record FunnelDto(
    int Purchased,
    int Started,
    int Completed,
    double? StartedPercent,
    double? CompletedPercent,
    FunnelTransition? BiggestLoss,
    double? AverageHoursToStart,
    double? AverageHoursToCompletion);
