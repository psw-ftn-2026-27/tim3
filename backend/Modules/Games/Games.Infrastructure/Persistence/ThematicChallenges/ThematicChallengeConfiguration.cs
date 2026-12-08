using Games.Domain.ThematicChallenges;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.ThematicChallenges;

internal static class ThematicChallengeConfiguration
{
    public static void ConfigureThematicChallenges(this ModelBuilder modelBuilder)
    {
        ConfigureThematicChallenge(modelBuilder.Entity<ThematicChallenge>());
    }

    private static void ConfigureThematicChallenge(EntityTypeBuilder<ThematicChallenge> builder)
    {
        builder.Property(thematicChallenge => thematicChallenge.Name).HasMaxLength(200);
        builder.Property(thematicChallenge => thematicChallenge.Status).HasConversion<string>().HasMaxLength(20);

        builder.OwnsOne(thematicChallenge => thematicChallenge.Place, place =>
        {
            place.Property(value => value.Kind).HasConversion<string>().HasMaxLength(20);
            place.Property(value => value.Name).HasMaxLength(200);
        });
    }
}
