using Games.Domain.Competitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.Competitions;

internal static class CompetitionConfiguration
{
    public static void ConfigureCompetitions(this ModelBuilder modelBuilder)
    {
        ConfigureCompetition(modelBuilder.Entity<Competition>());
    }

    private static void ConfigureCompetition(EntityTypeBuilder<Competition> builder)
    {
        builder.Property(competition => competition.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(competition => competition.Status).HasConversion<string>().HasMaxLength(20);

        builder.OwnsOne(competition => competition.GatheringLocation);
    }
}
