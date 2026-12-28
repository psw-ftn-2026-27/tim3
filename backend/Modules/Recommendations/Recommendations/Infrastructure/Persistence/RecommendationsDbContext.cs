using Microsoft.EntityFrameworkCore;
using Recommendations.Core;
using Recommendations.Core.Preferences;
using Recommendations.Infrastructure.Persistence.Preferences;

namespace Recommendations.Infrastructure.Persistence;

internal sealed class RecommendationsDbContext : DbContext, IUnitOfWork
{
    public RecommendationsDbContext(DbContextOptions<RecommendationsDbContext> options) : base(options) { }

    public DbSet<RecommendationPreferences> RecommendationPreferences => Set<RecommendationPreferences>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("recommendations");
        builder.ConfigureRecommendationPreferences();
    }
}
