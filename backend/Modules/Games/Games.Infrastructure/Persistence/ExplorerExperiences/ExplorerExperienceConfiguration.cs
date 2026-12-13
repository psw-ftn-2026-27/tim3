using Games.Domain.ExplorerExperiences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.ExplorerExperiences;

internal static class ExplorerExperienceConfiguration
{
    public static void ConfigureExplorerExperiences(this ModelBuilder modelBuilder)
    {
        ConfigureExplorerExperience(modelBuilder.Entity<ExplorerExperience>());
    }

    private static void ConfigureExplorerExperience(EntityTypeBuilder<ExplorerExperience> builder)
    {
        builder.Property(explorerExperience => explorerExperience.Id).ValueGeneratedNever();
        builder.HasIndex(explorerExperience => explorerExperience.ExplorerId).IsUnique();
    }
}
