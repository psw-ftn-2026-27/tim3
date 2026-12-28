namespace Recommendations.Infrastructure.Graph;

// Settings under Recommendations:GraphRefresh.
internal sealed class GraphRefreshOptions
{
    // The longest time between two rebuilds.
    public TimeSpan Interval { get; set; }
    // How long a requested refresh waits for others, so that several changes give one rebuild.
    public TimeSpan Delay { get; set; }
}
