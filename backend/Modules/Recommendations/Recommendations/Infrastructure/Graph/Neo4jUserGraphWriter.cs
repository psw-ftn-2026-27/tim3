using Exploration.Contracts;
using Neo4j.Driver;
using Payment.Contracts;
using Recommendations.Core.UserGraph;
using Social.Contracts;

namespace Recommendations.Infrastructure.Graph;

internal sealed class Neo4jUserGraphWriter : IUserGraphWriter
{
    private const int BatchSize = 1000;

    private const string AddFollowsQuery = """
        UNWIND $rows AS row
        MERGE (follower:User {id: row.followerId})
        MERGE (followed:User {id: row.followedId})
        MERGE (follower)-[:FOLLOWS]->(followed)
        """;

    private const string AddMembershipsQuery = """
        UNWIND $rows AS row
        MERGE (user:User {id: row.userId})
        MERGE (club:Club {id: row.clubId})
        MERGE (user)-[:MEMBER_OF]->(club)
        """;

    private const string AddCompletionsQuery = """
        UNWIND $rows AS row
        MERGE (user:User {id: row.userId})
        MERGE (tour:Tour {id: row.tourId})
        MERGE (user)-[completion:COMPLETED]->(tour)
        SET completion.completedAt = row.completedAt
        """;

    private const string AddPurchasesQuery = """
        UNWIND $rows AS row
        MERGE (user:User {id: row.userId})
        MERGE (tour:Tour {id: row.tourId})
        MERGE (user)-[:BOUGHT]->(tour)
        """;

    private readonly Neo4jConnection _connection;

    public Neo4jUserGraphWriter(Neo4jConnection connection)
    {
        _connection = connection;
    }

    public async Task ReplaceAsync(
        List<UserFollow> follows,
        List<UserClubMembership> memberships,
        List<TourCompletion> completions,
        List<TourPurchase> purchases)
    {
        await using var session = _connection.OpenSession();
        if (session is null)
        {
            return;
        }

        await EnsureConstraintsAsync(session);
        await session.ExecuteWriteAsync(async transaction =>
        {
            await RunAsync(transaction, "MATCH (node:User|Club|Tour) DETACH DELETE node");
            await AddLinksAsync(transaction, AddFollowsQuery, follows.Select(ToRow));
            await AddLinksAsync(transaction, AddMembershipsQuery, memberships.Select(ToRow));
            await AddLinksAsync(transaction, AddCompletionsQuery, completions.Select(ToRow));
            await AddLinksAsync(transaction, AddPurchasesQuery, purchases.Select(ToRow));
        });
    }

    // A constraint also creates the index that finds a node by its ID. Neo4j does not allow a schema
    // change in the same transaction as data, so these run before the replacement.
    private static async Task EnsureConstraintsAsync(IAsyncSession session)
    {
        await session.ExecuteWriteAsync(transaction => RunAsync(transaction,
            "CREATE CONSTRAINT user_id IF NOT EXISTS FOR (user:User) REQUIRE user.id IS UNIQUE"));
        await session.ExecuteWriteAsync(transaction => RunAsync(transaction,
            "CREATE CONSTRAINT club_id IF NOT EXISTS FOR (club:Club) REQUIRE club.id IS UNIQUE"));
        await session.ExecuteWriteAsync(transaction => RunAsync(transaction,
            "CREATE CONSTRAINT tour_id IF NOT EXISTS FOR (tour:Tour) REQUIRE tour.id IS UNIQUE"));
    }

    private static async Task AddLinksAsync(IAsyncQueryRunner transaction, string query, IEnumerable<object> links)
    {
        foreach (var rows in links.Chunk(BatchSize))
        {
            await RunAsync(transaction, query, new { rows });
        }
    }

    private static async Task RunAsync(IAsyncQueryRunner transaction, string query, object? parameters = null)
    {
        var cursor = await transaction.RunAsync(query, parameters);
        await cursor.ConsumeAsync();
    }

    private static object ToRow(UserFollow follow)
    {
        return new { followerId = follow.FollowerId.ToString(), followedId = follow.FollowedId.ToString() };
    }

    private static object ToRow(UserClubMembership membership)
    {
        return new { userId = membership.UserId.ToString(), clubId = membership.ClubId.ToString() };
    }

    private static object ToRow(TourCompletion completion)
    {
        return new
        {
            userId = completion.UserId.ToString(),
            tourId = completion.TourId.ToString(),
            completedAt = completion.FirstCompletedAt
        };
    }

    private static object ToRow(TourPurchase purchase)
    {
        return new { userId = purchase.BuyerId.ToString(), tourId = purchase.TourId.ToString() };
    }
}
