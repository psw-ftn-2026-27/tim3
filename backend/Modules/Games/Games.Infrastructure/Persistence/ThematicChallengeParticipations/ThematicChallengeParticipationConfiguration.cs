using Games.Domain.ThematicChallengeParticipations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.ThematicChallengeParticipations;

internal static class ThematicChallengeParticipationConfiguration
{
    public static void ConfigureThematicChallengeParticipations(this ModelBuilder modelBuilder)
    {
        ConfigureThematicChallengeParticipation(modelBuilder.Entity<ThematicChallengeParticipation>());
    }

    private static void ConfigureThematicChallengeParticipation(EntityTypeBuilder<ThematicChallengeParticipation> builder)
    {
        builder.Property(participation => participation.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(participation => new { participation.ExplorerId, participation.ThematicChallengeId }).IsUnique();

        builder.PrimitiveCollection(participation => participation.SolvedChallengeIds)
            .HasField("_solvedChallengeIds")
            .HasDefaultValueSql("'{}'::uuid[]");
    }
}
