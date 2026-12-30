using Games.Domain.ExplorerClubSelections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.ExplorerClubSelections;

internal static class ExplorerClubSelectionConfiguration
{
    public static void ConfigureExplorerClubSelections(this ModelBuilder modelBuilder)
    {
        ConfigureExplorerClubSelection(modelBuilder.Entity<ExplorerClubSelection>());
    }

    private static void ConfigureExplorerClubSelection(EntityTypeBuilder<ExplorerClubSelection> builder)
    {
        builder.Property(explorerClubSelection => explorerClubSelection.Id).ValueGeneratedNever();
        // P2: two simultaneous first selections cannot both be saved.
        builder.HasIndex(explorerClubSelection => explorerClubSelection.ExplorerId).IsUnique();
    }
}
