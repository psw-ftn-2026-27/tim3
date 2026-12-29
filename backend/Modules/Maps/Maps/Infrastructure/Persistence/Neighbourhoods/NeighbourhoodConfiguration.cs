using Maps.Core.Neighbourhoods;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Maps.Infrastructure.Persistence.Neighbourhoods;

internal static class NeighbourhoodConfiguration
{
    public static void ConfigureNeighbourhoods(this ModelBuilder modelBuilder)
    {
        ConfigureNeighbourhood(modelBuilder.Entity<Neighbourhood>());
    }

    private static void ConfigureNeighbourhood(EntityTypeBuilder<Neighbourhood> builder)
    {
        builder.Property(neighbourhood => neighbourhood.Id).ValueGeneratedNever();

        // The points are always read and replaced together, and a JSON array keeps their order.
        builder.OwnsOne(neighbourhood => neighbourhood.Boundary, boundary =>
        {
            boundary.ToJson();
            boundary.OwnsMany(value => value.Points);
        });
        builder.Navigation(neighbourhood => neighbourhood.Boundary).IsRequired();
    }
}
