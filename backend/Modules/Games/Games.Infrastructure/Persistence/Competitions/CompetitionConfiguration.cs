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
        // The details and the limits keep the columns they had before they were grouped into value objects.
        builder.OwnsOne(competition => competition.Details, details =>
        {
            details.Property(value => value.Name).HasColumnName("Name").HasMaxLength(CompetitionDetails.MaxNameLength);
            details.Property(value => value.Description).HasColumnName("Description");
            details.Property(value => value.ExperienceGained).HasColumnName("ExperienceGained");
        });
        builder.OwnsOne(competition => competition.Limits, limits =>
        {
            limits.Property(value => value.MaxParticipants).HasColumnName("MaxParticipants");
            limits.Property(value => value.MaxTeamSize).HasColumnName("MaxTeamSize");
        });
    }
}
