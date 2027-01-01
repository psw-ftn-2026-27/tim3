using Games.Application;
using Games.Domain.Competitions;
using Games.Domain.ExplorerClubSelections;
using Games.Domain.ExplorerExperiences;
using Games.Domain.Lobbies;
using Games.Domain.LocationChallenges;
using Games.Domain.PersonalGoals;
using Games.Domain.QuizParticipations;
using Games.Domain.Quizzes;
using Games.Domain.Races;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.SocialChallenges;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Games.Infrastructure.Persistence.Competitions;
using Games.Infrastructure.Persistence.ExplorerClubSelections;
using Games.Infrastructure.Persistence.ExplorerExperiences;
using Games.Infrastructure.Persistence.Lobbies;
using Games.Infrastructure.Persistence.LocationChallengeParticipations;
using Games.Infrastructure.Persistence.LocationChallenges;
using Games.Infrastructure.Persistence.PersonalGoals;
using Games.Infrastructure.Persistence.QuizParticipations;
using Games.Infrastructure.Persistence.Quizzes;
using Games.Infrastructure.Persistence.Races;
using Games.Infrastructure.Persistence.SocialChallengeExecutions;
using Games.Infrastructure.Persistence.SocialChallenges;
using Games.Infrastructure.Persistence.ThematicChallengeParticipations;
using Games.Infrastructure.Persistence.ThematicChallenges;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shared.Domain.Exceptions;

namespace Games.Infrastructure.Persistence;

internal sealed class GamesDbContext : DbContext, IUnitOfWork
{
    public GamesDbContext(DbContextOptions<GamesDbContext> options) : base(options) { }

    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<SocialChallenge> SocialChallenges => Set<SocialChallenge>();
    public DbSet<LocationChallenge> LocationChallenges => Set<LocationChallenge>();
    public DbSet<LocationChallengeParticipation> LocationChallengeParticipations => Set<LocationChallengeParticipation>();
    public DbSet<QuizParticipation> QuizParticipations => Set<QuizParticipation>();
    public DbSet<SocialChallengeExecution> SocialChallengeExecutions => Set<SocialChallengeExecution>();
    public DbSet<ThematicChallenge> ThematicChallenges => Set<ThematicChallenge>();
    public DbSet<ExplorerExperience> ExplorerExperiences => Set<ExplorerExperience>();
    public DbSet<PersonalGoal> PersonalGoals => Set<PersonalGoal>();
    public DbSet<ThematicChallengeParticipation> ThematicChallengeParticipations => Set<ThematicChallengeParticipation>();
    public DbSet<Competition> Competitions => Set<Competition>();
    public DbSet<Lobby> Lobbies => Set<Lobby>();
    public DbSet<Race> Races => Set<Race>();
    public DbSet<ExplorerClubSelection> ExplorerClubSelections => Set<ExplorerClubSelection>();

    async Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception) when (IsRaceChange(exception))
        {
            // Somebody else changed the race after this request had read it.
            throw new DomainException("The competition changed at the same time. Try again.");
        }
        catch (DbUpdateException exception) when (IsDuplicate(exception, "IX_Races_LobbyId"))
        {
            // Somebody else made the first move in the game after this request had seen none.
            throw new DomainException("The competition changed at the same time. Try again.");
        }
        catch (DbUpdateConcurrencyException exception) when (IsLobbyChange(exception))
        {
            // Somebody else changed the lobby after this request had read it.
            throw new DomainException("The lobby changed at the same time. Try again.");
        }
        catch (DbUpdateConcurrencyException exception) when (exception.Entries.Any(entry => entry.Entity is Quiz))
        {
            // Somebody else changed the quiz after this request had read it.
            throw new DomainException("The quiz changed at the same time. Try again.");
        }
        catch (DbUpdateException exception) when (IsDuplicate(exception, "IX_Lobbies_CompetitionId_Number"))
        {
            // Somebody else opened a lobby after this request had checked that there was none.
            throw new DomainException("This competition already has a lobby.");
        }
        catch (DbUpdateException exception) when (IsDuplicate(exception, "IX_LobbyMembers_ExplorerId_JoinNumber"))
        {
            // The same explorer joined another lobby after this request had checked that they were in none.
            throw new DomainException("You are already in another lobby.");
        }
    }

    private static bool IsRaceChange(DbUpdateConcurrencyException exception)
    {
        return exception.Entries.Any(entry => entry.Entity is Race or RaceParticipant or RaceMember);
    }

    private static bool IsLobbyChange(DbUpdateConcurrencyException exception)
    {
        return exception.Entries.Any(entry => entry.Entity is Lobby or LobbyMember or LobbyTeam);
    }

    private static bool IsDuplicate(DbUpdateException exception, string indexName)
    {
        return exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            SchemaName: "games"
        } postgres && postgres.ConstraintName == indexName;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("games");
        builder.ConfigureQuizzes();
        builder.ConfigureSocialChallenges();
        builder.ConfigureLocationChallenges();
        builder.ConfigureLocationChallengeParticipations();
        builder.ConfigureQuizParticipations();
        builder.ConfigureSocialChallengeExecutions();
        builder.ConfigureThematicChallenges();
        builder.ConfigureExplorerExperiences();
        builder.ConfigurePersonalGoals();
        builder.ConfigureThematicChallengeParticipations();
        builder.ConfigureCompetitions();
        builder.ConfigureLobbies();
        builder.ConfigureRaces();
        builder.ConfigureExplorerClubSelections();
    }
}
