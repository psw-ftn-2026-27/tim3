using Exploration.Application;
using Exploration.Domain.AudioGuides;
using Exploration.Domain.Reviews;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence.AudioGuides;
using Exploration.Infrastructure.Persistence.Reviews;
using Exploration.Infrastructure.Persistence.TourExecutions;
using Exploration.Infrastructure.Persistence.Tours;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence;

internal sealed class ExplorationDbContext : DbContext, IUnitOfWork
{
    public ExplorationDbContext(DbContextOptions<ExplorationDbContext> options) : base(options) { }

    public DbSet<Tour> Tours => Set<Tour>();
    public DbSet<TourExecution> TourExecutions => Set<TourExecution>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<AudioGuide> AudioGuides => Set<AudioGuide>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("exploration");
        builder.ConfigureTours();
        builder.ConfigureTourExecutions();
        builder.ConfigureReviews();
        builder.ConfigureAudioGuides();
    }
}
