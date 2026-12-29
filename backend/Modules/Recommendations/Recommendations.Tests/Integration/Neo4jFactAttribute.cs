using Xunit;

namespace Recommendations.Tests.Integration;

// A test that needs a real Neo4j. It is skipped only where no password is set; once one is set, the
// test runs and fails if Neo4j is down. It deletes the users, clubs and tours in that graph, which
// the application rebuilds at its next start.
public sealed class Neo4jFactAttribute : FactAttribute
{
    public Neo4jFactAttribute()
    {
        if (!Neo4jTestSettings.HasPassword)
        {
            Skip = "Neo4j is not configured: set Neo4j:Password in the user-secrets of Host.Api "
                + "(docs/protocols/podesavanje-radne-stanice.md) or in the variable Neo4j__Password.";
        }
    }
}
