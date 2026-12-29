using Microsoft.Extensions.Options;
using Neo4j.Driver;

namespace Recommendations.Infrastructure.Graph;

// One instance for the whole application, because the driver holds the connection pool. Creating
// the driver does not connect, so the application starts without Neo4j.
internal sealed class Neo4jConnection : IDisposable
{
    // The only database in Neo4j Community.
    private const string DatabaseName = "neo4j";

    // A page waits for the graph, so an unreachable one must be given up on quickly.
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(2);

    private readonly IDriver? _driver;

    public Neo4jConnection(IOptions<Neo4jOptions> options)
    {
        if (options.Value.IsConfigured)
        {
            _driver = GraphDatabase.Driver(
                options.Value.Uri,
                AuthTokens.Basic(options.Value.Username, options.Value.Password),
                config => config
                    .WithConnectionTimeout(ConnectionTimeout)
                    .WithConnectionAcquisitionTimeout(ConnectionTimeout)
                    .WithMaxTransactionRetryTime(TimeSpan.Zero));
        }
    }

    // False when no address or password is set, as on a workstation without Neo4j.
    public bool IsConfigured => _driver is not null;

    // Null when the graph is not configured.
    public IAsyncSession? OpenSession()
    {
        return _driver?.AsyncSession(config => config.WithDatabase(DatabaseName));
    }

    public void Dispose()
    {
        _driver?.Dispose();
    }
}
