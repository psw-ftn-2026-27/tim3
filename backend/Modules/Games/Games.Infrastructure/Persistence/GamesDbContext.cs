using Games.Application;
using Games.Domain.Competitions;
using Games.Domain.ExplorerClubSelections;
using Games.Domain.ExplorerExperiences;
using Games.Domain.LocationChallenges;
using Games.Domain.PersonalGoals;
using Games.Domain.QuizParticipations;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.SocialChallenges;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Games.Infrastructure.Persistence.Competitions;
using Games.Infrastructure.Persistence.ExplorerClubSelections;
using Games.Infrastructure.Persistence.ExplorerExperiences;
using Games.Infrastructure.Persistence.LocationChallengeParticipations;
using Games.Infrastructure.Persistence.LocationChallenges;
using Games.Infrastructure.Persistence.PersonalGoals;
using Games.Infrastructure.Persistence.QuizParticipations;
using Games.Infrastructure.Persistence.Quizzes;
using Games.Infrastructure.Persistence.SocialChallengeExecutions;
using Games.Infrastructure.Persistence.SocialChallenges;
using Games.Infrastructure.Persistence.ThematicChallengeParticipations;
using Games.Infrastructure.Persistence.ThematicChallenges;
using Microsoft.EntityFrameworkCore;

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
    public DbSet<ExplorerClubSelection> ExplorerClubSelections => Set<ExplorerClubSelection>();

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
        builder.ConfigureExplorerClubSelections();
    }
}
