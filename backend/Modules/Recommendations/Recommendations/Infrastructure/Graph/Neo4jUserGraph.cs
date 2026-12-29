using Microsoft.Extensions.Logging;
using Neo4j.Driver;
using Recommendations.Core.UserGraph;

namespace Recommendations.Infrastructure.Graph;

internal sealed class Neo4jUserGraph : IUserGraph
{
    // A page waits for the graph, so a slow answer must be given up on quickly.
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

    // Neither end may also be on the way: a direct follow, which is ignored, would otherwise come back as
    // a longer way around. For the same reason the other person is not in followedCount.
    private const string ConnectionQuery = """
        MATCH (me:User {id: $userId}), (other:User {id: $otherUserId})
        WHERE other <> me AND NOT other.id IN $optedOutUserIds
        MATCH SHORTEST 1 (me)
            (()-[:FOLLOWS]->(between:User
                WHERE between <> me AND between <> other AND NOT between.id IN $optedOutUserIds)){1,3}
            ()-[:FOLLOWS]->(other)
        RETURN
            COUNT {
                MATCH (me)-[:FOLLOWS]->(followed:User)-[:FOLLOWS]->(other)
                WHERE NOT followed.id IN $optedOutUserIds
            } AS sharedFollowCount,
            COUNT {
                MATCH (me)-[:FOLLOWS]->(followed:User)
                WHERE followed <> other AND NOT followed.id IN $optedOutUserIds
            } AS followedCount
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

    private readonly Neo4jConnection _connection;
    private readonly ILogger<Neo4jUserGraph> _logger;

    public Neo4jUserGraph(Neo4jConnection connection, ILogger<Neo4jUserGraph> logger)
    {
        _connection = connection;
        _logger = logger;
    }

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

    public async Task<UserConnection?> FindConnectionAsync(
        Guid userId, Guid otherUserId, IReadOnlyList<Guid> optedOutUserIds)
    {
        var connections = await ReadAsync(
            ConnectionQuery,
            new
            {
                userId = userId.ToString(),
                otherUserId = otherUserId.ToString(),
                optedOutUserIds = ToStrings(optedOutUserIds)
            },
            record => new UserConnection(true, ToSharedFollows(record)));
        return connections?.FirstOrDefault(UserConnection.None);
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

    // Null when the graph is not configured or does not answer.
    private async Task<List<T>?> ReadAsync<T>(string query, object parameters, Func<IRecord, T> toResult)
    {
        await using var session = _connection.OpenSession();
        if (session is null)
        {
            return null;
        }

        try
        {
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

    private static SharedFollows ToSharedFollows(IRecord record)
    {
        return new SharedFollows(record["sharedFollowCount"].As<int>(), record["followedCount"].As<int>());
    }

    private static LinkedUser ToLinkedUser(IRecord record)
    {
        return new LinkedUser(
            Guid.Parse(record["userId"].As<string>()),
            ToSharedFollows(record),
            record["sharedClubIds"].As<List<string>>().Select(Guid.Parse).ToList());
    }
}
