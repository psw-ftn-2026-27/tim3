namespace Recommendations.Infrastructure.Graph;

// Settings under Neo4j. The password comes from user-secrets or Neo4j__Password, never from a file
// under version control.
internal sealed class Neo4jOptions
{
    public string Uri { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";

    public bool IsConfigured => Uri != "" && Password != "";
}
