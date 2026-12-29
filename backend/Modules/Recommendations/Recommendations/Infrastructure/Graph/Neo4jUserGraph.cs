using Exploration.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Neo4j.Driver;
using Payment.Contracts;
using Recommendations.Core.UserGraph;
using Social.Contracts;

namespace Recommendations.Infrastructure.Graph;

// One instance for the whole application, because the driver holds the connection pool. Creating
// the driver does not connect, so the application starts without Neo4j.
internal sealed class Neo4jUserGraph : IUserGraph, IDisposable
{
    // The only database in Neo4j Community.
    private const string DatabaseName = "neo4j";
    private const int BatchSize = 1000;

    // A page waits for the graph, so an unreachable one must be given up on quickly.
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan QueryTimeout = TimeSpan.FromSeconds(3);

    // Opted-out people are left out of followedCount too: SharedFollows compares it with sharedFollowCount,
    // so both must count the same people.
    private const string LinkedUsersQuery = """
        MATCH (me:User {id: $userId})
        CALL (me) {
            MATCH (me)-[:FOLLOWS]->(followed:User)-[:FOLLOWS]->(candidate:User)
            WHERE NOT followed.id IN $optedOutUserIds
            RETURN candidate
            UNION
            MATCH (me)-[:MEMBER_OF]->(:Club)<-[:MEMBER_OF]-(candidate:User)
            RETURN candidate
        }
        WITH me, candidate
        WHERE candidate <> me
            AND NOT candidate.id IN $excludedUserIds
            AND NOT candidate.id IN $optedOutUserIds
            AND NOT (me)-[:FOLLOWS]->(candidate)
        WITH candidate,
            COUNT {
                MATCH (me)-[:FOLLOWS]->(followed:User)-[:FOLLOWS]->(candidate)
                WHERE NOT followed.id IN $optedOutUserIds
            } AS sharedFollowCount,
            COUNT {
                MATCH (me)-[:FOLLOWS]->(followed:User)
                WHERE NOT followed.id IN $optedOutUserIds
            } AS followedCount,
            COLLECT {
                MATCH (me)-[:MEMBER_OF]->(club:Club)<-[:MEMBER_OF]-(candidate)
                RETURN club.id
            } AS sharedClubIds
        RETURN candidate.id AS userId, sharedFollowCount, followedCount, sharedClubIds
        ORDER BY sharedFollowCount + size(sharedClubIds) DESC, userId
        LIMIT $limit
        """;

    // A user has one COMPLETED link per tour, so they count once and a tour never follows itself.
    private const string TourTransitionsQuery = """
        MATCH (from:Tour)<-[completion:COMPLETED]-(user:User)
        WHERE from.id IN $fromTourIds
            AND NOT user.id IN $optedOutUserIds
        CALL (user, completion) {
            MATCH (user)-[later:COMPLETED]->(next:Tour)
            WHERE later.completedAt > completion.completedAt
            RETURN next
            ORDER BY later.completedAt
            LIMIT 1
        }
        RETURN from.id AS fromTourId, next.id AS toTourId, count(user) AS userCount
        ORDER BY userCount DESC, fromTourId, toTourId
        LIMIT $limit
        """;

    private const string PopularToursQuery = """
        MATCH (tour:Tour)<-[:BOUGHT]-(buyer:User)
        WHERE NOT tour.id IN $excludedTourIds
            AND NOT buyer.id IN $optedOutUserIds
            AND NOT EXISTS { (:User {id: $userId})-[:BOUGHT|COMPLETED]->(tour) }
        RETURN tour.id AS tourId, count(buyer) AS buyerCount
        ORDER BY buyerCount DESC, tourId
        LIMIT $limit
        """;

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

    private readonly IDriver? _driver;
    private readonly ILogger<Neo4jUserGraph> _logger;

    public Neo4jUserGraph(IOptions<Neo4jOptions> options, ILogger<Neo4jUserGraph> logger)
    {
        _logger = logger;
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

    public bool IsConfigured => _driver is not null;

    public Task<List<LinkedUser>?> FindLinkedUsersAsync(
        Guid userId, IReadOnlyList<Guid> excludedUserIds, IReadOnlyList<Guid> optedOutUserIds, int limit)
    {
        return ReadAsync(
            LinkedUsersQuery,
            new
            {
                userId = userId.ToString(),
                excludedUserIds = ToStrings(excludedUserIds),
                optedOutUserIds = ToStrings(optedOutUserIds),
                limit
            },
            ToLinkedUser);
    }

    public Task<List<TourTransition>?> FindTourTransitionsAsync(
        IReadOnlyList<Guid> fromTourIds, IReadOnlyList<Guid> optedOutUserIds, int limit)
    {
        return ReadAsync(
            TourTransitionsQuery,
            new { fromTourIds = ToStrings(fromTourIds), optedOutUserIds = ToStrings(optedOutUserIds), limit },
            ToTourTransition);
    }

    public Task<List<Guid>?> FindPopularTourIdsAsync(
        Guid userId, IReadOnlyList<Guid> excludedTourIds, IReadOnlyList<Guid> optedOutUserIds, int limit)
    {
        return ReadAsync(
            PopularToursQuery,
            new
            {
                userId = userId.ToString(),
                excludedTourIds = ToStrings(excludedTourIds),
                optedOutUserIds = ToStrings(optedOutUserIds),
                limit
            },
            record => Guid.Parse(record["tourId"].As<string>()));
    }

    public async Task ReplaceAsync(
        List<UserFollow> follows,
        List<UserClubMembership> memberships,
        List<TourCompletion> completions,
        List<TourPurchase> purchases)
    {
        if (_driver is null)
        {
            return;
        }

        await using var session = OpenSession(_driver);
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

    public void Dispose()
    {
        _driver?.Dispose();
    }

    // Null when the graph is not configured or does not answer.
    private async Task<List<T>?> ReadAsync<T>(string query, object parameters, Func<IRecord, T> toResult)
    {
        if (_driver is null)
        {
            return null;
        }

        try
        {
            await using var session = OpenSession(_driver);
            var records = await session.ExecuteReadAsync(
                async transaction =>
                {
                    var cursor = await transaction.RunAsync(query, parameters);
                    return await cursor.ToListAsync();
                },
                config => config.WithTimeout(QueryTimeout));
            return records.Select(toResult).ToList();
        }
        catch (Neo4jException exception)
        {
            _logger.LogWarning("The recommendation graph is not available: {Reason}", exception.Message);
            return null;
        }
    }

    private static IAsyncSession OpenSession(IDriver driver)
    {
        return driver.AsyncSession(config => config.WithDatabase(DatabaseName));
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

    private static List<string> ToStrings(IReadOnlyList<Guid> ids)
    {
        return ids.Select(id => id.ToString()).ToList();
    }

    private static TourTransition ToTourTransition(IRecord record)
    {
        return new TourTransition(
            Guid.Parse(record["fromTourId"].As<string>()),
            Guid.Parse(record["toTourId"].As<string>()),
            record["userCount"].As<int>());
    }

    private static LinkedUser ToLinkedUser(IRecord record)
    {
        return new LinkedUser(
            Guid.Parse(record["userId"].As<string>()),
            new SharedFollows(record["sharedFollowCount"].As<int>(), record["followedCount"].As<int>()),
            record["sharedClubIds"].As<List<string>>().Select(Guid.Parse).ToList());
    }
}
