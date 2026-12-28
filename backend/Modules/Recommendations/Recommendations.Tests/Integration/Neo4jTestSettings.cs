using Microsoft.Extensions.Configuration;

namespace Recommendations.Tests.Integration;

// Where the tests find Neo4j: the user-secrets of Host.Api, or the environment variables that CI sets.
internal static class Neo4jTestSettings
{
    private static readonly IConfiguration Configuration = new ConfigurationBuilder()
        .AddUserSecrets<Program>()
        .AddEnvironmentVariables()
        .Build();

    // Not localhost: Windows tries its IPv6 address first, where Neo4j does not listen, and that alone
    // takes as long as the connection timeout.
    public static string Uri => Configuration["Neo4j:Uri"] ?? "bolt://127.0.0.1:7687";

    public static bool HasPassword => !string.IsNullOrEmpty(Configuration["Neo4j:Password"]);
}
